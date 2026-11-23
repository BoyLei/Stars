using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能执行器工厂（动态注册 + 自动扫描）。
    /// <para>
    /// 职责：
    /// <list type="bullet">
    ///   <item>在启动时自动扫描所有 [CustomSkill] 标记的类</item>
    ///   <item>根据技能 ID 创建对应的执行器</item>
    ///   <item>支持动态注册新的执行器</item>
    ///   <item>为未注册的技能回退使用通用框架</item>
    /// </list>
    /// </para>
    /// <para>
    /// 设计模式：工厂 + 注册表
    /// </para>
    /// </summary>
    public sealed class SkillExecutorFactory
    {
        // ── 特殊技能执行器的类型注册表 ────────────────────
        private static readonly Dictionary<int, Type> _customExecutorTypes = new();
        private static bool _initialized = false;

        // ── 初始化（自动扫描）────────────────────────────

        /// <summary>
        /// 自动扫描程序集，注册所有 [CustomSkill] 标记的类。
        /// <para>
        /// 应在游戏启动时调用（或通过 [RuntimeInitializeOnLoadMethod]）。
        /// </para>
        /// </summary>
        public static void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;

            // ── 扫描当前程序集中所有类型 ────────────────
            var assembly = typeof(SkillExecutorFactory).Assembly;
            var customTypes = assembly.GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface)
                .Where(t => t.GetCustomAttribute<CustomSkillAttribute>() != null)
                .Where(t => typeof(ISkillExecutor).IsAssignableFrom(t));

            foreach (var type in customTypes)
            {
                var attr = type.GetCustomAttribute<CustomSkillAttribute>();
                _customExecutorTypes[attr.SkillId] = type;

                Debug.Log($"[SkillExecutorFactory] Registered custom skill executor: " +
                    $"SkillId={attr.SkillId}, Type={type.Name}");
            }

            Debug.Log($"[SkillExecutorFactory] Total custom executors registered: {_customExecutorTypes.Count}");
        }

        // ── 动态注册（运行时） ──────────────────────────

        /// <summary>
        /// 手动注册一个特定技能的执行器类型。
        /// <para>
        /// 可用于运行时动态添加新的执行器。
        /// </para>
        /// </summary>
        /// <param name="skillId">技能 ID</param>
        /// <param name="executorType">执行器类型，必须实现 ISkillExecutor</param>
        /// <exception cref="ArgumentException">如果 executorType 不实现 ISkillExecutor</exception>
        public static void RegisterCustomSkill(int skillId, Type executorType)
        {
            if (!typeof(ISkillExecutor).IsAssignableFrom(executorType))
            {
                throw new ArgumentException(
                    $"Type '{executorType.Name}' must implement ISkillExecutor interface.",
                    nameof(executorType));
            }

            _customExecutorTypes[skillId] = executorType;

            Debug.Log($"[SkillExecutorFactory] Registered custom skill: " +
                $"SkillId={skillId}, Type={executorType.Name}");
        }

        /// <summary>
        /// 注销一个特定技能的执行器。
        /// </summary>
        /// <param name="skillId">技能 ID</param>
        /// <returns>是否成功注销</returns>
        public static bool UnregisterCustomSkill(int skillId)
        {
            var removed = _customExecutorTypes.Remove(skillId);
            if (removed)
            {
                Debug.Log($"[SkillExecutorFactory] Unregistered custom skill: SkillId={skillId}");
            }
            return removed;
        }

        // ── 创建执行器 ──────────────────────────────────

        /// <summary>
        /// 为指定的技能创建一个执行器。
        /// <para>
        /// 优先级：
        /// <list type="number">
        ///   <item>查询注册的特殊执行器</item>
        ///   <item>回退到通用框架（加载技能配置）</item>
        /// </list>
        /// </para>
        /// </summary>
        /// <param name="skillId">技能 ID</param>
        /// <returns>对应的技能执行器实例</returns>
        /// <remarks>
        /// 创建的执行器是新实例，多次调用会生成多个对象。
        /// 如果需要对象池管理，应由调用方实现。
        /// </remarks>
        public static ISkillExecutor CreateExecutor(int skillId)
        {
            // ── 1. 查询特殊执行器 ──────────────────────
            if (_customExecutorTypes.TryGetValue(skillId, out var executorType))
            {
                try
                {
                    var instance = Activator.CreateInstance(executorType);
                    return (ISkillExecutor)instance;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SkillExecutorFactory] Failed to create custom executor " +
                        $"for SkillId={skillId}, Type={executorType.Name}: {ex.Message}");
                }
            }

            // ── 2. 回退到通用框架 ──────────────────────
            var config = LoadSkillConfig(skillId);
            if (config != null)
            {
                return new GenericSkillExecutor(config);
            }

            // ── 3. 都失败了，返回空执行器 ──────────────
            Debug.LogWarning($"[SkillExecutorFactory] No executor found for SkillId={skillId}, " +
                $"returning null executor");
            return new NullSkillExecutor();
        }

        // ── 辅助方法 ────────────────────────────────────

        /// <summary>
        /// 加载技能配置（从资源或配置系统）。
        /// </summary>
        private static SkillPhaseConfig LoadSkillConfig(int skillId)
        {
            // TODO: 实现从配置系统加载技能配置
            // 这里先返回 null（配置系统尚未实现）
            return null;
        }

        // ── 调试方法 ────────────────────────────────────

        /// <summary>
        /// 获取已注册的所有自定义技能 ID。（调试用）
        /// </summary>
        public static IEnumerable<int> GetRegisteredSkillIds()
        {
            return _customExecutorTypes.Keys;
        }

        /// <summary>
        /// 获取注册的自定义技能数量。（调试用）
        /// </summary>
        public static int GetRegisteredSkillCount()
        {
            return _customExecutorTypes.Count;
        }
    }

    // ════════════════════════════════════════════════════════════
    // 通用执行器（框架基础）
    // ════════════════════════════════════════════════════════════

    /// <summary>
    /// 通用技能执行器（支持所有通过配置定义的技能）。
    /// <para>
    /// 职责：执行标准的技能阶段流程（无特殊逻辑）。
    /// </para>
    /// </summary>
    public sealed class GenericSkillExecutor : ISkillExecutor
    {
        private readonly SkillPhaseConfig _config;

        public GenericSkillExecutor(SkillPhaseConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public void Execute(SkillContext context)
        {
            // TODO: 实现通用的技能执行流程
            // 这里是骨架，具体实现由 SkillScheduler 或其他系统负责
            if (_config == null)
                return;

            // 按阶段执行
            foreach (var evt in _config.Events ?? System.Array.Empty<SkillFrameEvent>())
            {
                // 触发事件
                context?.OnFrameEvent(evt);
            }
        }
    }

    // ════════════════════════════════════════════════════════════
    // 空执行器（避免 null 引用）
    // ════════════════════════════════════════════════════════════

    /// <summary>
    /// 空技能执行器（Null Object 模式）。
    /// <para>
    /// 当找不到匹配的执行器时返回此对象，避免 null 引用异常。
    /// </para>
    /// </summary>
    public sealed class NullSkillExecutor : ISkillExecutor
    {
        public void Execute(SkillContext context)
        {
            // 什么都不做
        }
    }
}
