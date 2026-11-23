namespace StarGame.BattleRefactor.Skill
{
    /// <summary>单次技能施法的执行状态</summary>
    public enum SkillRunnerState
    {
        Idle = 0,
        /// <summary>已发请求，等待服务器确认阶段进入</summary>
        PendingServer = 1,
        /// <summary>服务器已确认，正在逐帧执行</summary>
        Running = 2,
        /// <summary>到达 InputGate，时间轴冻结，等待玩家二次输入</summary>
        WaitingInput = 3,
        /// <summary>正常完成</summary>
        Completed = 4,
        /// <summary>被打断（来自服务器或更高优先级技能）</summary>
        Interrupted = 5,
    }
}
