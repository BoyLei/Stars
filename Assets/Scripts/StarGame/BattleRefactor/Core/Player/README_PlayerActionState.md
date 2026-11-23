# 玩家状态机（PlayerActionState & IPlayerStateMachine）使用指南

## 概述

玩家状态机用于追踪玩家在战斗中的动作状态（Idle、Walk、Run、InSkill、Stunned 等），为技能系统提供状态信息。

### 核心设计

```
IPlayerStateMachine
  ├─ GetCurrentState()      查询当前状态
  ├─ IsInState(state)       检查是否在某状态
  ├─ EnterState(state)      进入状态
  ├─ ExitState(state)       离开状态
  ├─ CanAction()            能否释放技能
  ├─ IsControlled()         是否被控制
  ├─ OnSkillStart/End()     技能生命周期
  └─ ...

PlayerActionState (枚举)
  ├─ Idle          闲置
  ├─ Walk          行走
  ├─ Run           奔跑
  ├─ InSkill       释放技能
  ├─ Stunned       被击晕
  ├─ ControlledEffect  被控制
  ├─ Dead          死亡
  └─ ...
```

---

## 快速开始

### 1. 创建状态机

```csharp
using StarGame.BattleRefactor.Player;

// 为玩家创建状态机
IPlayerStateMachine stateMachine = new SimplePlayerStateMachine(playerId: 1001);
```

### 2. 添加到 SkillContext

```csharp
var context = new SkillContext
{
    CasterId = 1001,
    SkillId = 101,
    PlayerStateMachine = stateMachine,
    // ...其他字段
};
```

### 3. 在执行器中使用

```csharp
[CustomSkill(101)]
public class MySkillExecutor : ISkillExecutor
{
    public void Execute(SkillContext context)
    {
        var machine = context.PlayerStateMachine;
        
        // 检查能否释放技能
        if (!machine.CanAction())
        {
            Debug.Log("Cannot cast skill, player is busy or controlled");
            return;
        }
        
        // 进入技能状态
        machine.OnSkillStart(context.SkillId);
        
        // 执行技能逻辑...
        
        // 技能结束，返回到闲置状态
        machine.OnSkillEnd(context.SkillId);
    }
}
```

---

## PlayerActionState 状态详解

| 状态 | 值 | 说明 | CanAction | IsControlled |
|------|-----|------|----------|------------|
| **Idle** | 0 | 闲置（默认） | ✓ | ✗ |
| **Walk** | 1 | 行走 | ✓ | ✗ |
| **Run** | 2 | 奔跑 | ✓ | ✗ |
| **InSkill** | 3 | 释放技能 | ✗ | ✗ |
| **Stunned** | 4 | 被击晕 | ✗ | ✓ |
| **Disabled** | 5 | 禁用 | ✗ | ✓ |
| **Dead** | 6 | 死亡 | ✗ | ✓ |
| **NpcInteract** | 7 | NPC 交互 | ✗ | ✗ |
| **InPassive** | 8 | 被动技能 | ✓ | ✗ |
| **ControlledEffect** | 9 | 控制效果 | ✗ | ✓ |

### 状态含义

- **CanAction = true**：玩家可以释放技能（Idle/Walk/Run/InPassive）
- **IsControlled = true**：玩家受到控制无法操作（Stunned/Disabled/ControlledEffect/Dead）

---

## API 参考

### 获取状态

```csharp
// 获取当前状态
PlayerActionState state = machine.GetCurrentState();

// 检查是否在特定状态
if (machine.IsInState(PlayerActionState.Stunned))
    Debug.Log("Player is stunned");

// 快捷查询方法
if (machine.CanAction())              // 能否释放技能
    Debug.Log("Can cast skill");

if (machine.IsControlled())           // 是否被控制
    Debug.Log("Player is controlled");

if (machine.IsDead())                 // 是否已死亡
    Debug.Log("Player is dead");
```

### 转换状态

```csharp
// 进入状态（幂等操作）
machine.EnterState(PlayerActionState.Walk);

// 离开状态（只有在当前状态匹配时才返回 true）
if (machine.ExitState(PlayerActionState.Walk))
    Debug.Log("Successfully exited walk state");

// 强制转换（覆盖当前状态）
machine.ForceChangeState(PlayerActionState.Stunned);
```

### 技能相关

```csharp
// 技能开始
machine.OnSkillStart(skillId: 101);
// → 自动转换到 InSkill 状态

// 技能结束
machine.OnSkillEnd(skillId: 101);
// → 自动转换回 Idle 状态

// 获取实体 ID（用于日志）
ulong entityId = machine.GetEntityId();
```

---

## 实现示例

### 基础：检查能否释放技能

```csharp
[CustomSkill(101)]
public class SafeSkillExecutor : ISkillExecutor
{
    public void Execute(SkillContext context)
    {
        var machine = context.PlayerStateMachine ?? new NullPlayerStateMachine();
        
        // 防守式编程
        if (machine.IsControlled())
        {
            Debug.Log("Skill blocked: player is controlled");
            return;
        }
        
        if (!machine.CanAction())
        {
            Debug.Log("Skill blocked: player cannot act");
            return;
        }
        
        // 执行技能
        ExecuteSkillLogic(context);
    }
    
    private void ExecuteSkillLogic(SkillContext context) { }
}
```

### 中级：维护技能链

```csharp
[CustomSkill(102)]
public class ChainedSkillExecutor : ISkillExecutor
{
    private int _chainCount = 0;
    
    public void Execute(SkillContext context)
    {
        var machine = context.PlayerStateMachine ?? new NullPlayerStateMachine();
        
        // 开始新链
        machine.OnSkillStart(context.SkillId);
        _chainCount++;
        
        // 执行当前链段
        Debug.Log($"[Chained Skill] Segment {_chainCount}");
        ExecuteSegment(_chainCount);
        
        // 检查是否继续链接或结束
        if (_chainCount >= 3)
        {
            machine.OnSkillEnd(context.SkillId);
            _chainCount = 0;
        }
    }
    
    private void ExecuteSegment(int chainCount) { }
}
```

### 高级：处理打断

```csharp
[CustomSkill(103)]
public class InterruptibleSkillExecutor : ISkillExecutor
{
    private int _executionPhase = 0;
    
    public void Execute(SkillContext context)
    {
        var machine = context.PlayerStateMachine ?? new NullPlayerStateMachine();
        
        machine.OnSkillStart(context.SkillId);
        
        try
        {
            // 阶段 1：准备
            if (!TryExecutePhase1(context))
                return;
            
            // 检查是否被打断
            if (machine.IsControlled())
            {
                Debug.Log("Skill interrupted!");
                machine.OnSkillEnd(context.SkillId);
                return;
            }
            
            // 阶段 2：执行
            ExecutePhase2(context);
            
            // 阶段 3：收尾
            ExecutePhase3(context);
        }
        finally
        {
            machine.OnSkillEnd(context.SkillId);
        }
    }
    
    private bool TryExecutePhase1(SkillContext context) => true;
    private void ExecutePhase2(SkillContext context) { }
    private void ExecutePhase3(SkillContext context) { }
}
```

---

## 最佳实践

### ✅ DO

```csharp
// 1. 防守式编程：始终检查空值
var machine = context.PlayerStateMachine ?? new NullPlayerStateMachine();

// 2. 在执行前检查状态
if (!machine.CanAction())
    return;

// 3. 总是成对调用 OnSkillStart / OnSkillEnd
machine.OnSkillStart(skillId);
try
{
    // ... 执行逻辑
}
finally
{
    machine.OnSkillEnd(skillId);
}

// 4. 使用快捷方法
if (machine.IsControlled()) { }  // 比 IsInState(Stunned) 更清晰

// 5. 记录状态转换（有助于调试）
Debug.Log($"State transition: {machine.GetCurrentState()}");
```

### ❌ DON'T

```csharp
// 1. ❌ 不要假设 PlayerStateMachine 非空
var state = context.PlayerStateMachine.GetCurrentState();  // ← 可能 NPE

// 2. ❌ 不要在不调用 OnSkillEnd 的情况下离开
machine.OnSkillStart(skillId);
// ... 忘记了 OnSkillEnd!

// 3. ❌ 不要直接改动玩家状态（除非有充分理由）
machine.ForceChangeState(PlayerActionState.Dead);  // ← 只在调试时用

// 4. ❌ 不要假设状态机的行为（可能是自定义实现）
if (machine is SimplePlayerStateMachine) { }  // ← 避免类型检查
```

---

## 与技能系统的集成

### SkillContext 新增字段

```csharp
public class SkillContext
{
    // ... 旧字段
    
    /// <summary>
    /// 释放者的玩家状态机
    /// </summary>
    public IPlayerStateMachine PlayerStateMachine { get; set; }
}
```

### 完整的集成示例

```csharp
public class IntegratedSkillSystem : MonoBehaviour
{
    private IPlayerStateMachine _playerStateMachine;
    
    public void Initialize(ulong playerId)
    {
        // 创建状态机
        _playerStateMachine = new SimplePlayerStateMachine(playerId);
    }
    
    public void CastSkill(int skillId, ulong targetId)
    {
        // 创建上下文（包含状态机）
        var context = new SkillContext
        {
            CasterId = _playerStateMachine.GetEntityId(),
            SkillId = skillId,
            TargetId = targetId,
            PlayerStateMachine = _playerStateMachine
        };
        
        // 创建并执行
        var executor = SkillExecutorFactory.CreateExecutor(skillId);
        executor.Execute(context);
    }
    
    private void Update()
    {
        // 状态转换示例
        if (Input.GetKeyDown(KeyCode.W))
            _playerStateMachine.EnterState(PlayerActionState.Walk);
        
        if (Input.GetKeyUp(KeyCode.W))
            _playerStateMachine.ExitState(PlayerActionState.Walk);
    }
}
```

---

## 测试示例

```csharp
[Test]
public void SkillExecutor_ShouldCheckPlayerState()
{
    // Arrange
    var machine = new SimplePlayerStateMachine(1001);
    var context = new SkillContext
    {
        SkillId = 101,
        PlayerStateMachine = machine
    };
    
    // 设置为受控状态
    machine.EnterState(PlayerActionState.Stunned);
    
    // Act
    var executor = new MySkillExecutor();
    executor.Execute(context);
    
    // Assert
    // （验证技能未执行）
}
```

---

## 常见问题

| 问题 | 答案 |
|------|------|
| PlayerStateMachine 可以为空吗？ | 可以。使用 `?? new NullPlayerStateMachine()` 安全处理 |
| 能否直接改变状态？ | 可以，使用 ForceChangeState()，但仅用于调试 |
| 支持自定义状态吗？ | 支持。继承 IPlayerStateMachine 创建自定义实现 |
| 状态机是线程安全的吗？ | SimplePlayerStateMachine 不是。在多线程环境使用需要锁保护 |
| 如何处理状态转换事件？ | 可以在状态机中添加委托（如 OnStateChanged） |

---

## 文件导航

```
BattleRefactor/Core/Player/
├─ IPlayerStateMachine.cs      [接口 + PlayerActionState 枚举]
├─ SimplePlayerStateMachine.cs [简单实现 + Null 实现]
└─ README_PlayerActionState.md [本文档]

BattleRefactor/Tests/EditMode/Player/
└─ PlayerStateMachineTests.cs  [18+ NUnit 用例]

Core/Skill/
└─ ISkillExecutor.cs           [已更新，支持 PlayerStateMachine]
```

---

**下一步：集成 SkillScheduler 与 PlayerStateMachine** 🎮
