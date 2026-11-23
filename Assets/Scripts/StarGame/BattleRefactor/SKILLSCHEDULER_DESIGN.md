# SkillScheduler 实现总结

## 核心职责

`SkillScheduler` 实现 `ISkillScheduler` 接口，负责单个实体的技能调度：
- **技能请求管理**：检查 CD、打断判定、创建 Runner
- **多阶段链式转场**：自动查询下一阶段配置并创建新 Runner
- **服务器回包分发**：转发 OnServerSkillStart、OnServerEffect 等回调到当前 Runner
- **生命周期管理**：Runner 对象池复用，无 GC 分配

## 接口设计

### ISkillPhaseRepository
将配置查询解耦，支持灵活的数据源（表格、数据库、配置表）：
- `GetPhaseConfig(skillId, phaseIndex)` - 查询阶段配置
- `GetSkillCooldown(skillId)` - 查询技能 CD 剩余时间
- `SetSkillCooldown(skillId, duration)` - 设置技能 CD

### ISkillRunnerPool
支持对象池模式，减少 GC：
- `Rent()` - 获取或创建 Runner
- `Return(runner)` - 归还 Runner

## 核心实现流程

### 1. 技能请求（RequestUseSkill）
```
1. 检查当前技能是否可被打断
2. 查询技能第一阶段配置（phaseIndex=0）
3. CD 检查（通过 Repository）
4. 打断当前活跃技能（如存在）
5. 从池中获取 Runner，初始化 Phase 0
6. 返回 true（等待服务器确认）
```

### 2. 服务器确认（OnServerSkillStart）
```
->  转发给当前 Runner.OnServerConfirm(serverStartFrame)
->  Runner 从 PendingServer 转移到 Running
```

### 3. 时间推进（Tick）
```
->  转发给当前 Runner.Tick(deltaTime)
->  Runner 自动检查帧事件、InputGate、阶段完成
```

### 4. 阶段转场（链式）
```
Runner 自然完成 (Completed)
  |
  v
Context.OnPhaseTransitionRequest(nextPhaseIndex)
  |
  v
SkillExecutionContextAdapter 拦截（关键！）
  |
  v
SkillScheduler.OnPhaseTransition(nextPhaseIndex)
  |
  +-- 如果 nextPhaseIndex == -1 → 技能结束，清空 activeRunner
  |
  +-- 如果存在下一阶段 → 查询配置 → 创建新 Runner
      (复用当前 _contextAdapter，进入 PendingServer)
```

## 关键设计决策

### 1. SkillExecutionContextAdapter（适配器模式）
```cpp
class SkillExecutionContextAdapter : ISkillExecutionContext {
    void OnPhaseTransitionRequest(int targetPhaseIndex, ...) {
        // 先通知外层 Context（游戏逻辑）
        _inner.OnPhaseTransitionRequest(...);
        // 再处理 Scheduler 内部链式转场
        _scheduler.OnPhaseTransition(targetPhaseIndex);
    }
}
```
**优点**：
- 游戏逻辑与 Scheduler 调度完全解耦
- Runner 只需实现 ISkillRunner，无需知道 Scheduler 存在
- 链式转场逻辑高内聚，不污染 Runner

### 2. 无 GC 对象池集成
- Runner 通过 ISkillRunnerPool 管理生命周期
- Reset() → Return() → Rent() 循环
- 同一技能多次使用、连续技能链式转场都复用 Runner 实例

### 3. 配置解耦（Repository 模式）
- GetPhaseConfig() 不关心配置存储位置
- GetSkillCooldown() 支持外部 CD 管理系统
- 便于单元测试与集成不同数据源

## 单元测试覆盖（13 个用例）

| 场景 | 用例数 |
|------|--------|
| 基本生命周期 | 3 |
| 服务器回包 | 3 |
| 打断逻辑 | 2 |
| 链式转场 | 2 |
| InputGate（连招） | 1 |
| 对象池复用 | 1 |
| ForceCancel | 1 |

所有用例均不涉及 UnityEngine 依赖，纯 C# 逻辑验证。

## 与 SkillPhaseRunner 的关系

| 职责 | SkillPhaseRunner | SkillScheduler |
|------|-----------------|----------------|
| 单阶段执行 | ✓ | × |
| 多阶段链式 | × | ✓ |
| 帧事件触发 | ✓ | × |
| InputGate 处理 | ✓ | × |
| 技能排队/打断 | × | ✓ |
| CD 管理 | × | ✓ |
| 下一阶段查询 | × | ✓ |

## 集成建议

### BattleWorld 层面
```csharp
class BattleEntity {
    private SkillScheduler _skillScheduler;
    
    public bool TryUseSkill(int skillId) {
        var context = new GameSkillExecutionContext(this);
        return _skillScheduler.RequestUseSkill(skillId, context);
    }
    
    public void Tick(float deltaTime) {
        _skillScheduler.Tick(deltaTime);
    }
}
```

### 推荐的 Repository 实现
```csharp
class GameSkillPhaseRepository : ISkillPhaseRepository {
    // 从 SkillDataTable + SkillTimelineConfig 查询
    // 从 SkillCooldownManager 查询/设置 CD
    // 支持技能升级、阿卡特卡等修饰符
}
```

## 已知限制

1. **单活跃 Runner**：不支持同时释放多个技能（如宠物技能、场景事件）
   - 解决方案：未来可扩展为 HashMap<skillId, Runner> 或 Runner[] _runners
   
2. **没有技能队列**：RequestUseSkill 返回 false 时直接丢弃
   - 解决方案：可在 Scheduler 上层添加队列，或由 BattleController 管理
   
3. **CD 完全委托给 Repository**
   - 当前测试中 FakeRepository 手动 SetSkillCooldown()
   - 实际使用需要 Repository 实现自动计时（TimeProvider）

## 下一阶段（Phase 3）

1. **PlayerActionState** - 玩家动作状态机（Idle/Walk/InSkill/Dead）
2. **DamageFormula** - 伤害计算（从现有 EffectUtils 提取）
3. **集成测试** - BattleWorld + SkillScheduler 端到端
4. **性能优化** - Scheduler 轮询优化（如果有大量实体）
