namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能时间轴上的输入等待节点（二次输入 / 连招衔接）。
    /// <para>
    /// Runner 到达 <see cref="Frame"/> 时冻结时间轴，进入
    /// <see cref="SkillRunnerState.WaitingInput"/> 状态，开始倒计时。
    /// </para>
    /// <para>有两条出路：</para>
    /// <list type="bullet">
    ///   <item>玩家在 <see cref="TimeoutFrames"/> 内调用 <c>TryProvideInput()</c>
    ///         → 转场到 <see cref="InputBranchPhaseIndex"/></item>
    ///   <item>超时 → 转场到 <see cref="TimeoutBranchPhaseIndex"/></item>
    /// </list>
    /// </summary>
    public struct SkillInputGate
    {
        /// <summary>到达此本地帧（有效帧）时开始监听输入</summary>
        public int Frame;
        /// <summary>超时帧数（基准帧，Runner 内部按 speedMultiplier 缩放）</summary>
        public int TimeoutFrames;
        /// <summary>玩家输入后转跳的 PhaseIndex（-1 = 技能结束）</summary>
        public int InputBranchPhaseIndex;
        /// <summary>超时后转跳的 PhaseIndex（-1 = 技能结束）</summary>
        public int TimeoutBranchPhaseIndex;
    }
}
