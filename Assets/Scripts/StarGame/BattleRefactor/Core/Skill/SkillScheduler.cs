using System;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 单个实体的技能调度器实现（排队 / 打断 / CD 检测 / 多阶段链式转场）。
    /// <para>
    /// 职责：
    /// <list type="bullet">
    ///   <item>维护单个活跃 Runner（一次只有一个技能在执行）</item>
    ///   <item>处理技能请求，执行 CD 检测和打断判定</item>
    ///   <item>创建和初始化 Runner 实例</item>
    ///   <item>转发服务器回包和用户输入到当前 Runner</item>
    ///   <item>处理阶段转场，支持链式转场到下一阶段</item>
    /// </list>
    /// </para>
    /// <para>
    /// 对象池友好：调用方可复用 SkillScheduler 实例（同一实体），
    /// 内部 Runner 通过池或工厂管理。
    /// </para>
    /// </summary>
    public sealed class SkillScheduler : ISkillScheduler
    {
        /// <summary>
        /// 技能配置查询接口（将配置解耦，支持外部数据库或表格）。
        /// <para>
        /// 调用方传入 <see cref="ISkillPhaseRepository"/>，
        /// Scheduler 通过其查询技能阶段配置。
        /// </para>
        /// </summary>
        public interface ISkillPhaseRepository
        {
            /// <summary>
            /// 查询技能的某个阶段配置。
            /// 返回 <c>null</c> 表示配置不存在（下一阶段为 -1）。
            /// </summary>
            SkillPhaseConfig GetPhaseConfig(int skillId, int phaseIndex);

            /// <summary>
            /// 查询技能的冷却时间（秒）。返回 <= 0 表示已冷却。
            /// 可选实现；如不支持，直接返回 0。
            /// </summary>
            float GetSkillCooldown(int skillId);

            /// <summary>
            /// 设置技能冷却（仅 Scheduler 内调用）。
            /// </summary>
            void SetSkillCooldown(int skillId, float cooldownSeconds);
        }

        /// <summary>
        /// Runner 对象池接口（支持自定义复用策略）。
        /// </summary>
        public interface ISkillRunnerPool
        {
            /// <summary>从池中获取一个 Runner（新建或复用）</summary>
            SkillPhaseRunner Rent();

            /// <summary>归还一个 Runner 到池中</summary>
            void Return(SkillPhaseRunner runner);
        }

        // ── 配置和依赖 ──────────────────────────────────────────────
        private readonly ISkillPhaseRepository _phaseRepository;
        private readonly ISkillRunnerPool _runnerPool;

        // ── 运行时状态 ──────────────────────────────────────────────
        private SkillPhaseRunner _activeRunner;
        private int _activeSkillId;
        private int _activePhaseIndex;
        private SkillExecutionContextAdapter _contextAdapter;

        // ── ISkillScheduler：属性 ────────────────────────────────────

        public SkillRunnerState ActiveState
        {
            get => _activeRunner?.State ?? SkillRunnerState.Idle;
        }

        public int ActiveSkillId
        {
            get => _activeSkillId;
        }

        // ── 构造函数 ─────────────────────────────────────────────────

        public SkillScheduler(ISkillPhaseRepository phaseRepository, ISkillRunnerPool runnerPool)
        {
            _phaseRepository = phaseRepository ?? throw new ArgumentNullException(nameof(phaseRepository));
            _runnerPool = runnerPool ?? throw new ArgumentNullException(nameof(runnerPool));

            _activeSkillId = 0;
            _activePhaseIndex = -1;
            _activeRunner = null;
            _contextAdapter = null;
        }

        // ── ISkillScheduler：请求技能 ────────────────────────────────

        /// <inheritdoc/>
        public bool RequestUseSkill(int skillId, ISkillExecutionContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            // ── 1. 检查当前技能是否可被打断 ──────────────────────────
            if (_activeRunner != null && !_activeRunner.Config.IsInterruptible)
            {
                return false; // 当前技能不可打断
            }

            // ── 2. 查询技能第一阶段配置 ──────────────────────────────
            var phaseConfig = _phaseRepository.GetPhaseConfig(skillId, 0);
            if (phaseConfig == null)
            {
                return false; // 技能配置不存在
            }

            // ── 3. CD 检查（通过 Repository）─────────────────────────
            if (_phaseRepository.GetSkillCooldown(skillId) > 0f)
            {
                return false; // 技能仍在 CD 中
            }

            // ── 4. 打断当前技能（如存在）────────────────────────────
            if (_activeRunner != null)
            {
                ReturnRunnerToPool(_activeRunner);
                _activeRunner = null;
                _activeSkillId = 0;
                _activePhaseIndex = -1;
            }

            // ── 5. 创建新 Runner 并初始化 ─────────────────────────────
            _activeRunner = _runnerPool.Rent();
            _contextAdapter = new SkillExecutionContextAdapter(context, this);
            _activeRunner.Init(phaseConfig, _contextAdapter);
            _activeSkillId = skillId;
            _activePhaseIndex = 0;

            // 技能成功启动，返回 true（但还需要服务器确认）
            return true;
        }

        // ── ISkillScheduler：服务器回包 ──────────────────────────────

        /// <inheritdoc/>
        public void OnServerSkillStart(int skillId, int serverStartFrame)
        {
            if (_activeRunner == null || _activeSkillId != skillId) return;
            _activeRunner.OnServerConfirm(serverStartFrame);
        }

        /// <inheritdoc/>
        public void OnServerSkillEnd(int skillId)
        {
            if (_activeRunner == null || _activeSkillId != skillId) return;

            // 服务器权威结束：立即打断当前 Runner
            ReturnRunnerToPool(_activeRunner);
            _activeRunner = null;
            _activeSkillId = 0;
            _activePhaseIndex = -1;
        }

        /// <inheritdoc/>
        public void OnServerEffect(int skillId, int effectId, int serverFrame)
        {
            if (_activeRunner == null || _activeSkillId != skillId) return;
            _activeRunner.OnServerEffect(effectId, serverFrame);
        }

        // ── ISkillScheduler：用户输入 ──────────────────────────────

        /// <inheritdoc/>
        public bool TryProvideInput(int inputData)
        {
            if (_activeRunner == null) return false;
            return _activeRunner.TryProvideInput(inputData);
        }

        // ── ISkillScheduler：帧更新 ──────────────────────────────────

        /// <inheritdoc/>
        public void Tick(float deltaTime)
        {
            if (_activeRunner == null) return;
            _activeRunner.Tick(deltaTime);
        }

        // ── ISkillScheduler：强制取消 ────────────────────────────────

        /// <inheritdoc/>
        public void ForceCancel()
        {
            if (_activeRunner != null)
            {
                ReturnRunnerToPool(_activeRunner);
                _activeRunner = null;
                _activeSkillId = 0;
                _activePhaseIndex = -1;
            }
        }

        // ── 内部方法：阶段转场 ────────────────────────────────────────

        /// <summary>
        /// 处理阶段转场。当当前 Runner 到达 Completed 状态时调用。
        /// 支持链式转场：如果下一阶段存在，自动创建新 Runner；
        /// 否则清空活跃技能。
        /// </summary>
        private void OnPhaseTransition(int nextPhaseIndex)
        {
            // ── 1. 如果下一阶段为 -1，技能完全结束 ──────────────────
            if (nextPhaseIndex == -1)
            {
                ReturnRunnerToPool(_activeRunner);
                _activeRunner = null;
                _activeSkillId = 0;
                _activePhaseIndex = -1;
                return;
            }

            // ── 2. 查询下一阶段配置 ──────────────────────────────────
            var nextPhaseConfig = _phaseRepository.GetPhaseConfig(_activeSkillId, nextPhaseIndex);
            if (nextPhaseConfig == null)
            {
                // 下一阶段配置不存在，技能结束
                ReturnRunnerToPool(_activeRunner);
                _activeRunner = null;
                _activeSkillId = 0;
                _activePhaseIndex = -1;
                return;
            }

            // ── 3. 链式转场：复用当前 Context，创建新 Runner ─────────
            ReturnRunnerToPool(_activeRunner);
            _activeRunner = _runnerPool.Rent();
            _activeRunner.Init(nextPhaseConfig, _contextAdapter);
            _activePhaseIndex = nextPhaseIndex;

            // 新 Runner 创建后需要等待服务器确认
        }

        /// <summary>
        /// 归还 Runner 到对象池。
        /// </summary>
        private void ReturnRunnerToPool(SkillPhaseRunner runner)
        {
            if (runner == null) return;
            runner.Reset();
            _runnerPool.Return(runner);
        }

        // ── 嵌入式适配器：拦截 Context 回调，处理阶段转场 ─────────────

        /// <summary>
        /// 包装 ISkillExecutionContext，在 OnPhaseTransitionRequest 时拦截，
        /// 触发链式转场逻辑。
        /// </summary>
        private sealed class SkillExecutionContextAdapter : ISkillExecutionContext
        {
            private readonly ISkillExecutionContext _inner;
            private readonly SkillScheduler _scheduler;

            public ulong OwnerId => _inner.OwnerId;
            public ulong TargetId => _inner.TargetId;
            public float SpeedMultiplier => _inner.SpeedMultiplier;

            public SkillExecutionContextAdapter(ISkillExecutionContext inner, SkillScheduler scheduler)
            {
                _inner = inner;
                _scheduler = scheduler;
            }

            public void OnClientEffect(SkillFrameEvent evt, int localFrame)
                => _inner.OnClientEffect(evt, localFrame);

            public void OnServerEffectConfirmed(SkillFrameEvent evt, int local, int server)
                => _inner.OnServerEffectConfirmed(evt, local, server);

            public void OnInputGateReached(int gateIndex, int timeoutFrames)
                => _inner.OnInputGateReached(gateIndex, timeoutFrames);

            public void OnPhaseTransitionRequest(int targetPhaseIndex, PhaseTransitionReason reason)
            {
                // 通知外层 Context（游戏逻辑），然后处理链式转场
                _inner.OnPhaseTransitionRequest(targetPhaseIndex, reason);
                _scheduler.OnPhaseTransition(targetPhaseIndex);
            }

            public void OnStateChanged(SkillRunnerState prev, SkillRunnerState next)
                => _inner.OnStateChanged(prev, next);
        }
    }
}
