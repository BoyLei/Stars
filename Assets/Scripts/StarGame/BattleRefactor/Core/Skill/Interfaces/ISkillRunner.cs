namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 单次技能施法执行器接口。
    /// <para>
    /// 生命周期：<c>Init</c> → <c>OnServerConfirm</c> → <c>Tick × N</c>
    /// → <c>Completed</c> 或 <c>Interrupted</c> → <c>Reset</c>（归还对象池）。
    /// </para>
    /// <para>对应现有 SkillStage(73KB) + StageHandle(38KB) 的帧驱动职责。</para>
    /// </summary>
    public interface ISkillRunner
    {
        SkillRunnerState State { get; }
        SkillPhaseConfig Config { get; }
        /// <summary>当前是否处于 <see cref="SkillRunnerState.WaitingInput"/> 状态</summary>
        bool IsWaitingForInput { get; }

        // ── 生命周期 ──────────────────────────────────────────────

        /// <summary>初始化并进入 <see cref="SkillRunnerState.PendingServer"/>。</summary>
        void Init(SkillPhaseConfig config, ISkillExecutionContext context);

        /// <summary>
        /// 服务器确认阶段开始，传入服务器帧号作为本阶段起始基准。
        /// 切换到 <see cref="SkillRunnerState.Running"/>。
        /// </summary>
        void OnServerConfirm(int serverStartFrame);

        /// <summary>每帧推进，由 SkillScheduler / BattleWorld 统一调用。</summary>
        void Tick(float deltaTime);

        /// <summary>归还对象池前调用，重置到 <see cref="SkillRunnerState.Idle"/>。</summary>
        void Reset();

        // ── 服务器权威效果 ─────────────────────────────────────────

        /// <summary>
        /// 服务器权威效果回包到达。
        /// Runner 在内部 pending 列表中找到对应事件，触发
        /// <see cref="ISkillExecutionContext.OnServerEffectConfirmed"/>。
        /// </summary>
        /// <param name="effectId">与 <see cref="SkillFrameEvent.EffectId"/> 对应</param>
        /// <param name="serverFrame">服务器帧号（用于时间轴校正）</param>
        void OnServerEffect(int effectId, int serverFrame);

        // ── 玩家输入 ──────────────────────────────────────────────

        /// <summary>
        /// 在 <see cref="SkillRunnerState.WaitingInput"/> 状态提供玩家输入（连招 / 蓄力确认）。
        /// 触发 <see cref="ISkillExecutionContext.OnPhaseTransitionRequest"/> 并返回 <c>true</c>；
        /// 非等待状态返回 <c>false</c>。
        /// </summary>
        bool TryProvideInput(int inputData);

        // ── 打断 ──────────────────────────────────────────────────

        /// <summary>
        /// 尝试打断当前阶段。
        /// 若 <see cref="SkillPhaseConfig.IsInterruptible"/> 为 <c>false</c> 则返回 <c>false</c>。
        /// </summary>
        bool TryInterrupt();
    }
}
