namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能执行上下文 — Runner 与外部世界的唯一通信接口。
    /// <para>
    /// <see cref="SkillPhaseRunner"/> 不直接引用任何 Game / Unity 类型；
    /// 所有运行时数据的读取和效果的触发均通过此接口完成，保证纯逻辑可测试性。
    /// </para>
    /// </summary>
    public interface ISkillExecutionContext
    {
        /// <summary>施法者实体 ID</summary>
        ulong OwnerId { get; }
        /// <summary>主目标实体 ID（0 = 无目标）</summary>
        ulong TargetId { get; }

        /// <summary>
        /// 攻速缩放系数（由 BuffSystem 实时写入）。
        /// 1.0 = 正常；2.0 = 两倍速；0.5 = 减速 50%。
        /// </summary>
        float SpeedMultiplier { get; }

        // ── 双轨道效果回调 ────────────────────────────────────────

        /// <summary>
        /// Client-track 帧事件：Runner 到达对应帧时立即触发（预播放）。
        /// 实现方路由到 AnimSystem / VfxSystem / SoundSystem 等。
        /// </summary>
        void OnClientEffect(SkillFrameEvent evt, int localFrame);

        /// <summary>
        /// Server-track 帧事件被服务器权威确认，现在触发（权威效果）。
        /// 实现方路由到 DamageSystem / DisplacementSystem / HitAnimSystem 等。
        /// </summary>
        /// <param name="evt">原始帧事件（含 EffectId / FloatParam / TargetShape 等）</param>
        /// <param name="localFrame">该效果在客户端时间轴上的本地帧号</param>
        /// <param name="serverFrame">服务器确认时的服务器帧号（可用于时间轴校正）</param>
        void OnServerEffectConfirmed(SkillFrameEvent evt, int localFrame, int serverFrame);

        // ── 输入门槛 / 转场 ──────────────────────────────────────

        /// <summary>
        /// Runner 到达 InputGate，开始监听玩家输入。
        /// 实现方显示连招提示 UI，并记录当前 gateIndex 以便路由输入。
        /// </summary>
        void OnInputGateReached(int gateIndex, int timeoutFrames);

        /// <summary>
        /// Runner 请求转场到指定阶段。
        /// Scheduler 收到后负责 Reset 旧 Runner、Init 新 Runner。
        /// </summary>
        /// <param name="targetPhaseIndex">目标 PhaseIndex（-1 = 技能结束）</param>
        /// <param name="reason">转场原因</param>
        void OnPhaseTransitionRequest(int targetPhaseIndex, PhaseTransitionReason reason);

        // ── 状态通知 ──────────────────────────────────────────────

        /// <summary>阶段状态变更通知（驱动 UI / 动画状态机）</summary>
        void OnStateChanged(SkillRunnerState previous, SkillRunnerState current);
    }
}
