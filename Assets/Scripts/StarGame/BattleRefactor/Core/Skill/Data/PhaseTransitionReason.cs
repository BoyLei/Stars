namespace StarGame.BattleRefactor.Skill
{
    /// <summary>技能阶段转场原因，随 <c>OnPhaseTransitionRequest</c> 回调传出。</summary>
    public enum PhaseTransitionReason
    {
        /// <summary>阶段正常播完（TotalFrames 到达）</summary>
        NaturalEnd = 0,
        /// <summary>玩家在 InputGate 窗口内提供了输入</summary>
        UserInput = 1,
        /// <summary>InputGate 等待超时，无输入</summary>
        InputTimeout = 2,
        /// <summary>服务器强制跳转（被打断后服务器指定下一阶段）</summary>
        ServerForced = 3,
    }
}
