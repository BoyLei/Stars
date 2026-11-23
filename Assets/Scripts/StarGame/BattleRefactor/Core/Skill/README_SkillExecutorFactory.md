# 技能执行器系统使用指南

## 概述

SkillExecutorFactory 是一个**动态注册 + 自动扫描**的技能执行器工厂。

### 核心思想

```
80% 的技能：配置驱动（通用框架）
20% 的技能：代码自定义（[CustomSkill] 标记）
```

---

## 快速开始

### Step 1：定义自定义技能执行器

```csharp
using StarGame.BattleRefactor.Skill;

// 标记技能 ID = 101
[CustomSkill(101)]
public class MyCustomSkillExecutor : ISkillExecutor
{
    public void Execute(SkillContext context)
    {
        // 自定义逻辑
        Debug.Log($"Executing skill {context.SkillId}");
    }
}
```

**要求**：
- ❌ 不需要继承任何基类
- ✅ 必须实现 `ISkillExecutor` 接口
- ✅ 必须用 `[CustomSkill(skillId)]` 特性标记

### Step 2：工厂自动注册

```csharp
// 游戏启动时自动调用（无需手动初始化）
SkillExecutorFactory.Initialize();
```

在 `SkillExecutorInitializer.cs` 中已经通过 `[RuntimeInitializeOnLoadMethod]` 自动完成。

### Step 3：创建并执行

```csharp
public class SkillSystem
{
    public void CastSkill(int skillId, SkillContext context)
    {
        // 创建执行器
        var executor = SkillExecutorFactory.CreateExecutor(skillId);
        
        // 执行技能
        executor.Execute(context);
    }
}
```

---

## 工作流示例

### 例 1：亚索 Q（状态叠加）

```csharp
[CustomSkill(101)]
public class YasuoQExecutor : ISkillExecutor
{
    private int _qCount = 0;
    
    public void Execute(SkillContext context)
    {
        _qCount++;
        
        if (_qCount < 3)
            ExecuteNormalSlash();     // 普通斜击
        else
            ExecuteTornadoSlash();    // 旋风斩
            _qCount = 0;
    }
    
    public void ResetCount() => _qCount = 0;
}
```

**特点**：
- 维护内部状态 `_qCount`
- 根据状态执行不同逻辑

### 例 2：阿卡丽 E（条件分支）

```csharp
[CustomSkill(102)]
public class AkaliEExecutor : ISkillExecutor
{
    private object _shadowClone = null;
    
    public void Execute(SkillContext context)
    {
        if (_shadowClone == null)
            CreateShadowClone(context);
        else
            SwapPosition(context);
    }
}
```

**特点**：
- 记录外部对象引用
- 根据引用判断第几次释放

### 例 3：纯配置技能（无需自定义）

```xml
<!-- skills/fireball_lv1.xml -->
<skill id="1001">
    <phase duration="0.3">
        <effect type="projectile" speed="10" />
    </phase>
    <phase duration="0.2">
        <effect type="damage" amount="50" />
    </phase>
</skill>
```

**特点**：
- 无需编程
- 直接用 `GenericSkillExecutor` 执行

---

## API 参考

### 创建执行器

```csharp
// 自动查询注册表，优先返回 [CustomSkill] 执行器
ISkillExecutor executor = SkillExecutorFactory.CreateExecutor(skillId);

// 执行
executor.Execute(context);
```

### 动态注册

```csharp
// 运行时注册新的执行器
SkillExecutorFactory.RegisterCustomSkill(skillId, typeof(MyExecutor));

// 取消注册
SkillExecutorFactory.UnregisterCustomSkill(skillId);
```

### 调试

```csharp
// 获取已注册的所有技能 ID
var skillIds = SkillExecutorFactory.GetRegisteredSkillIds();

// 获取注册数量
int count = SkillExecutorFactory.GetRegisteredSkillCount();
```

---

## 设计模式

### 工厂模式 + 注册表

```
SkillExecutorFactory
    ↓
    ├─ [CustomSkill] 标记的类 → _customExecutorTypes (字典)
    │                          ↓
    │                    反射扫描注册
    │
    └─ CreateExecutor(skillId)
       ├─ 查询字典 → 返回自定义执行器
       └─ 未找到 → 回退通用框架
```

### 优点

✅ 无需改工厂代码（添加新技能只需标记特性）  
✅ 自动扫描注册（无需手动 switch-case）  
✅ 支持运行时注册（灵活扩展）  
✅ 性能好（启动时一次性扫描）  

---

## 最佳实践

### ✅ DO

```csharp
// 1. 为每个特殊技能创建单独的类
[CustomSkill(101)]
public class SpecialSkillExecutor : ISkillExecutor { }

// 2. 使用有意义的命名
[CustomSkill(SkillId.YasuoQ)]  // ← 用常量，不要硬编码
public class YasuoQExecutor : ISkillExecutor { }

// 3. 添加详细的注释
/// <summary>
/// 亚索 Q 技能执行器
/// 特殊逻辑：第 3 次释放旋风斩
/// </summary>
[CustomSkill(101)]
public class YasuoQExecutor : ISkillExecutor { }

// 4. 在需要时重置内部状态
public void ResetState() => _qCount = 0;
```

### ❌ DON'T

```csharp
// 1. ❌ 不要忘记标记 [CustomSkill] 特性
public class MyExecutor : ISkillExecutor { }  // ← 不会被注册！

// 2. ❌ 不要依赖外部单例
[CustomSkill(101)]
public class BadExecutor : ISkillExecutor
{
    public void Execute(SkillContext context)
    {
        var player = GameManager.Instance.Player;  // ← 紧耦合
    }
}

// 3. ❌ 不要在 Execute() 中做初始化
[CustomSkill(101)]
public class BadExecutor : ISkillExecutor
{
    private int _value;
    
    public void Execute(SkillContext context)
    {
        if (_value == 0)
            _value = 10;  // ← 应该在构造函数中
    }
}

// 4. ❌ 不要共享状态（如果执行器被复用）
[CustomSkill(101)]
public class BadExecutor : ISkillExecutor
{
    private static List<int> _globalState = new();  // ← 易出错
}
```

---

## 扩展示例

### 案例 1：支持版本更新

```csharp
// 旧版本执行器
[CustomSkill(101)]
public class YasuoQExecutor_V1 : ISkillExecutor { }

// 新版本执行器（修复 bug）
[CustomSkill(102)]  // ← 新技能 ID
public class YasuoQExecutor_V2 : ISkillExecutor { }

// 两个版本可以共存
```

### 案例 2：条件注册

```csharp
public class SkillExecutorInitializer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod]
    private static void Initialize()
    {
        SkillExecutorFactory.Initialize();
        
        // 根据配置注册额外的执行器
        if (GameConfig.EnableCustomSkill_XYZ)
        {
            SkillExecutorFactory.RegisterCustomSkill(
                999, 
                typeof(CustomXYZExecutor)
            );
        }
    }
}
```

### 案例 3：热更新支持

```csharp
public class HotUpdateManager
{
    public void LoadCustomSkillsFromServer(CustomSkillData[] data)
    {
        foreach (var skillData in data)
        {
            // 从服务器加载 Lua/脚本
            var scriptType = CompileScriptToType(skillData.Script);
            
            // 动态注册
            SkillExecutorFactory.RegisterCustomSkill(
                skillData.SkillId, 
                scriptType
            );
        }
    }
}
```

---

## 常见问题

### Q: 为什么创建的执行器每次都是新实例？

**A**: 设计决策。如果需要对象池，应由 SkillSystem 或上层管理。

```csharp
// 上层可以实现对象池
public class SkillExecutorPool
{
    private Dictionary<int, Queue<ISkillExecutor>> _pools;
    
    public ISkillExecutor Rent(int skillId)
    {
        if (_pools[skillId].Count > 0)
            return _pools[skillId].Dequeue();
        
        return SkillExecutorFactory.CreateExecutor(skillId);
    }
}
```

### Q: 如何测试自定义技能执行器？

**A**: 单元测试很简单（无外部依赖）。

```csharp
[Test]
public void YasuoQExecutor_ThirdQShouldTornado()
{
    var executor = new YasuoQExecutor();
    var context = new SkillContext();
    
    // 前两次
    executor.Execute(context);
    executor.Execute(context);
    
    // 第三次
    executor.Execute(context);
    
    // Assert...
}
```

### Q: 技能 ID 冲突了怎么办？

**A**: 后注册的会覆盖前面的。

```csharp
SkillExecutorFactory.RegisterCustomSkill(101, typeof(ExecutorA));
SkillExecutorFactory.RegisterCustomSkill(101, typeof(ExecutorB));
// ↑ 现在 101 对应 ExecutorB
```

**建议**：使用常量定义技能 ID。

```csharp
public static class SkillId
{
    public const int YasuoQ = 101;
    public const int AkaliE = 102;
}

[CustomSkill(SkillId.YasuoQ)]  // ← 避免硬编码
public class YasuoQExecutor : ISkillExecutor { }
```

---

## 文件结构

```
Assets/Scripts/StarGame/BattleRefactor/Core/Skill/
  ├─ CustomSkillAttribute.cs          ← 特性定义
  ├─ ISkillExecutor.cs                ← 接口定义
  ├─ SkillExecutorFactory.cs          ← 工厂实现
  ├─ SkillExecutorInitializer.cs      ← 自动初始化
  ├─ Examples/
  │  └─ CustomSkillExecutors.cs       ← 示例实现
  └─ ... (其他)

Assets/Scripts/StarGame/BattleRefactor/Tests/EditMode/Skill/
  └─ SkillExecutorFactoryTests.cs     ← 单元测试
```

---

## 总结

| 特性 | 说明 |
|------|------|
| **自动扫描** | `[RuntimeInitializeOnLoadMethod]` 启动时自动调用 |
| **特性标记** | `[CustomSkill(skillId)]` 标记执行器类 |
| **工厂模式** | 统一创建接口，支持多种实现 |
| **回退机制** | 未注册的技能回退到通用框架 |
| **运行时扩展** | `RegisterCustomSkill()` 支持动态注册 |
| **无外部依赖** | 执行器是纯逻辑，易于测试 |

---

**祝你使用愉快！** 🎮
