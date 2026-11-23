namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能帧事件所属执行轨道。
    /// <para>
    /// 客户端预播轨 <see cref="Client"/> 在到达对应帧时立即触发（保障手感）。<br/>
    /// 服务器权威轨 <see cref="Server"/> 在 Runner 内部暂存，收到服务器回包后才触发
    /// （保障伤害/位移/受击等权威效果的一致性）。
    /// </para>
    /// </summary>
    public enum SkillTrack
    {
        /// <summary>客户端立即执行：动作 / 特效 / 音效 / 位移预播</summary>
        Client = 0,
        /// <summary>等待服务器权威确认后执行：伤害飘字 / 位移判定 / 受击动画</summary>
        Server = 1,
    }
}
