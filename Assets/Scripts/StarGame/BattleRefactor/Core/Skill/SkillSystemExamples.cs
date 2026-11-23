using System;
using UnityEngine;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 简单的技能系统集成示例。
    /// <para>
    /// 展示如何使用 SkillExecutorFactory 创建和执行技能。
    /// </para>
    /// </summary>
    public sealed class SimpleSkillSystem : MonoBehaviour
    {
        // ── 数据 ────────────────────────────────────────

        private int _casterId;
        private SkillContext _cachedContext = new SkillContext();

        // ── 生命周期 ────────────────────────────────────

        public void Initialize(int casterId)
        {
            _casterId = casterId;
            Debug.Log($"[SimpleSkillSystem] Initialized for caster {casterId}");
        }

        // ── 核心方法 ────────────────────────────────────

        /// <summary>
        /// 释放技能。
        /// </summary>
        public void CastSkill(int skillId, ulong targetId, Vector3 targetPos)
        {
            if (skillId <= 0)
            {
                Debug.LogError($"[SimpleSkillSystem] Invalid skill ID: {skillId}");
                return;
            }

            // ── 1. 准备上下文 ──────────────────────────
            PrepareContext(_casterId, skillId, targetId, targetPos);

            // ── 2. 创建执行器 ──────────────────────────
            ISkillExecutor executor = SkillExecutorFactory.CreateExecutor(skillId);
            if (executor == null)
            {
                Debug.LogError($"[SimpleSkillSystem] Failed to create executor for skill {skillId}");
                return;
            }

            // ── 3. 执行技能 ──────────────────────────
            try
            {
                executor.Execute(_cachedContext);
                Debug.Log($"[SimpleSkillSystem] Skill {skillId} executed successfully");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SimpleSkillSystem] Skill execution error: {ex.Message}\n{ex.StackTrace}");
            }
        }

        // ── 辅助方法 ────────────────────────────────────

        /// <summary>
        /// 准备技能执行上下文。
        /// </summary>
        private void PrepareContext(int casterId, int skillId, ulong targetId, Vector3 targetPos)
        {
            _cachedContext.CasterId = casterId;
            _cachedContext.SkillId = skillId;
            _cachedContext.TargetId = targetId;
            _cachedContext.CasterPosition = transform.position;
            _cachedContext.TargetPosition = targetPos;
            _cachedContext.Level = 1;  // TODO: 从玩家数据加载等级
        }

        // ── 调试方法 ────────────────────────────────────

        /// <summary>
        /// 打印所有已注册的技能（调试用）。
        /// </summary>
        public void PrintRegisteredSkills()
        {
            var skillIds = SkillExecutorFactory.GetRegisteredSkillIds();
            var count = SkillExecutorFactory.GetRegisteredSkillCount();

            Debug.Log($"[SimpleSkillSystem] Registered skills: {count}");
            foreach (var skillId in skillIds)
            {
                Debug.Log($"  - Skill ID: {skillId}");
            }
        }
    }

    /// <summary>
    /// 高级技能系统（支持队列、CD、打断）。
    /// </summary>
    public sealed class AdvancedSkillSystem : MonoBehaviour
    {
        // ── 数据 ────────────────────────────────────────

        private ulong _playerId;
        private ISkillScheduler _scheduler;

        // ── 配置接口实现示例 ────────────────────────────

        private sealed class SimplePhaseRepository : ISkillPhaseRepository
        {
            public SkillPhaseConfig GetPhaseConfig(int skillId, int phaseIndex)
            {
                // TODO: 从配置系统加载阶段配置
                return null;
            }

            public float GetSkillCooldown(int skillId)
            {
                // TODO: 从数据库查询 CD
                return 0f;
            }

            public void SetSkillCooldown(int skillId, float cooldown)
            {
                // TODO: 保存 CD 到数据库
            }
        }

        private sealed class SimpleRunnerPool : ISkillRunnerPool
        {
            private readonly System.Collections.Generic.Dictionary<Type, System.Collections.Generic.Queue<ISkillRunner>> _pools
                = new System.Collections.Generic.Dictionary<Type, System.Collections.Generic.Queue<ISkillRunner>>();

            public ISkillRunner Rent(SkillPhaseConfig config)
            {
                var type = typeof(SkillPhaseRunner);
                if (!_pools.ContainsKey(type))
                    _pools[type] = new System.Collections.Generic.Queue<ISkillRunner>();

                if (_pools[type].Count > 0)
                    return _pools[type].Dequeue();

                return new SkillPhaseRunner();
            }

            public void Return(ISkillRunner runner)
            {
                runner?.Reset();
                var type = runner.GetType();
                if (!_pools.ContainsKey(type))
                    _pools[type] = new System.Collections.Generic.Queue<ISkillRunner>();

                _pools[type].Enqueue(runner);
            }
        }

        // ── 初始化 ──────────────────────────────────────

        public void Initialize(ulong playerId)
        {
            _playerId = playerId;

            // TODO: 创建真实的 Repository 和 Pool 实现
            var repository = new SimplePhaseRepository();
            var pool = new SimpleRunnerPool();

            // _scheduler = new SkillScheduler(repository, pool);
            // _scheduler.Initialize(new SkillContext { CasterId = playerId });

            Debug.Log($"[AdvancedSkillSystem] Initialized for player {playerId}");
        }

        // ── 核心方法 ────────────────────────────────────

        /// <summary>
        /// 请求释放技能。
        /// </summary>
        public void RequestSkill(int skillId, ulong targetId, Vector3 targetPos)
        {
            var context = new SkillContext
            {
                CasterId = _playerId,
                SkillId = skillId,
                TargetId = targetId,
                TargetPosition = targetPos,
            };

            // _scheduler?.RequestUseSkill(skillId, context);
        }

        /// <summary>
        /// 处理服务器回包（技能开始）。
        /// </summary>
        public void OnServerSkillStart(int skillId, int frame)
        {
            // _scheduler?.OnServerSkillStart(skillId, frame);
        }

        /// <summary>
        /// 处理服务器回包（技能结束）。
        /// </summary>
        public void OnServerSkillEnd(int skillId, int frame)
        {
            // _scheduler?.OnServerSkillEnd(skillId, frame);
        }

        /// <summary>
        /// 每帧更新。
        /// </summary>
        private void Update()
        {
            if (_scheduler == null)
                return;

            _scheduler.Tick(Time.deltaTime);
        }
    }
}
