# SkillExecutorFactory 快速参考卡

## 1. 基本用法

### 标记技能（一行）
```csharp
[CustomSkill(101)]
public class MySkill : ISkillExecutor { ... }
```

### 创建和执行（两行）
```csharp
var executor = SkillExecutorFactory.CreateExecutor(101);
executor.Execute(new SkillContext { ... });
```

---

## 2. 三个示例技能

### YasuoQ (ID=101) - 状态叠加
```csharp
[CustomSkill(101)]
public class YasuoQExecutor : ISkillExecutor
{
    private int _qCount = 0;
    
    public void Execute(SkillContext context)
    {
        _qCount++;
        if (_qCount < 3)
            ExecuteNormalSlash();
        else
        {
            ExecuteTornadoSlash();
            _qCount = 0;
        }
    }
}
```

### AkaliE (ID=102) - 外部对象引用
```csharp
[CustomSkill(102)]
public class AkaliEExecutor : ISkillExecutor
{
    private object _shadowClone = null;
    
    public void Execute(SkillContext context)
    {
        if (_shadowClone == null)
            _shadowClone = CreateShadowClone();
        else
            SwapPosition();
    }
}
```

### RengarE (ID=103) - 条件分支
```csharp
[CustomSkill(103)]
public class RengarEExecutor : ISkillExecutor
{
    private ulong _markedTargetId = 0;
    
    public void Execute(SkillContext context)
    {
        if (_markedTargetId == 0)
            _markedTargetId = MarkTarget(context);
        else
            LeapToTarget(context);
    }
}
```

---

## 3. API 速查

```csharp
// 创建执行器
ISkillExecutor exec = SkillExecutorFactory.CreateExecutor(skillId);

// 动态注册
SkillExecutorFactory.RegisterCustomSkill(skillId, typeof(MyExecutor));

// 取消注册
SkillExecutorFactory.UnregisterCustomSkill(skillId);

// 调试查询
var count = SkillExecutorFactory.GetRegisteredSkillCount();
var ids = SkillExecutorFactory.GetRegisteredSkillIds();
```

---

## 4. SkillContext 数据类

```csharp
var context = new SkillContext
{
    CasterId = 1001,              // 释放者 ID
    TargetId = 2001,              // 目标 ID
    SkillId = 101,                // 技能 ID
    Level = 1,                    // 技能等级
    CasterPosition = Vector3.zero,// 释放位置
    TargetPosition = Vector3.one, // 目标位置
    CustomParams = new Dictionary<string, object>()  // 自定义参数
};
```

---

## 5. 编辑器菜单（Tools 菜单）

```
Tools/BattleRefactor/SkillExecutorFactory/
├─ Initialize Factory
├─ List All Registered Skills
├─ Test Create Executor - YasuoQ/AkaliE/RengarE
├─ Test Execute - YasuoQ/AkaliE
├─ Test Fallback - Unknown Skill
├─ Test Dynamic Registration
└─ Run All Tests
```

---

## 6. 最佳实践

### ✅ DO

```csharp
// 用常量定义技能 ID
[CustomSkill(SkillId.YasuoQ)]
public class YasuoQExecutor : ISkillExecutor { }

// 添加文档注释
/// <summary>
/// 亚索 Q 技能，第 3 次释放旋风斩
/// </summary>
[CustomSkill(101)]
public class YasuoQExecutor : ISkillExecutor { }

// 维护清晰的内部状态
private int _qCount = 0;
private object _externalRef = null;
```

### ❌ DON'T

```csharp
// ❌ 不要忘记标记特性
public class MyExecutor : ISkillExecutor { }  // ← 不会注册！

// ❌ 不要硬编码技能 ID
executor.CastSkill(101);  // ← 用常量

// ❌ 不要依赖单例
GameManager.Instance.Player  // ← 紧耦合
```

---

## 7. 工作流总结

```
启动
  ↓
[RuntimeInitializeOnLoadMethod]
  ↓
SkillExecutorFactory.Initialize()
  ↓
反射扫描 [CustomSkill] 标记
  ↓
存入 Dictionary<int, Type>
  ↓
运行时
  ↓
CreateExecutor(skillId)
  ↓
Activator.CreateInstance()
  ↓
返回新实例
  ↓
execute.Execute(context)
```

---

## 8. 技能 ID 管理（建议）

```csharp
public static class SkillId
{
    // 英雄技能 ID (1-100)
    public const int YasuoQ = 101;
    public const int YasuoW = 102;
    public const int YasuoE = 103;
    public const int YasuoR = 104;
    
    // 道具技能 ID (1000-1999)
    public const int PotionHeal = 1001;
    public const int ShieldBomb = 1002;
    
    // Buff 技能 ID (2000-2999)
    public const int StunEffect = 2001;
}

// 使用
[CustomSkill(SkillId.YasuoQ)]
public class YasuoQExecutor : ISkillExecutor { }
```

---

## 9. 常见问题

| 问题 | 答案 |
|------|------|
| 执行器每次都是新实例？ | 设计决策。上层可实现对象池。 |
| 如何测试执行器？ | 单元测试很简单（无外部依赖）。 |
| 技能 ID 冲突？ | 后注册覆盖。用常量避免。 |
| 支持热更新？ | 支持。通过 RegisterCustomSkill() 动态加载。 |

---

## 10. 文件位置

```
BattleRefactor/Core/Skill/
├─ CustomSkillAttribute.cs          [特性]
├─ ISkillExecutor.cs                [接口]
├─ SkillExecutorFactory.cs          [工厂]
├─ SkillExecutorInitializer.cs      [初始化]
├─ Examples/CustomSkillExecutors.cs [示例]
├─ Editor/SkillExecutorFactoryDebugMenu.cs [菜单]
├─ README_SkillExecutorFactory.md   [完整指南]
└─ ...

Tests/EditMode/Skill/
└─ SkillExecutorFactoryTests.cs     [测试]
```

---

## 11. 下一步

1. **定义技能 ID 常量** → SkillId.cs
2. **创建特殊技能** → [CustomSkill] 标记
3. **集成 SkillScheduler** → 连接工厂 + 调度器
4. **实现 PlayerActionState** → 连接玩家状态机

---

**快速参考完成！详见：README_SkillExecutorFactory.md**
