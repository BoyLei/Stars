namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能帧事件节点 — Timeline 导出的最小执行单元。
    /// 列表须按 <see cref="Frame"/> 升序排列，Runner 依此顺序逐帧消费。
    /// </summary>
    public struct SkillFrameEvent
    {
        /// <summary>基准帧号（Timeline 上的帧，由 Runner 内部乘以 speedMultiplier 得到有效帧）</summary>
        public int Frame;
        public SkillEventType Type;
        /// <summary>执行轨道：Client 立即触发 / Server 等服务器权威确认后触发</summary>
        public SkillTrack Track;
        /// <summary>Server-track 匹配键，与服务器回包中的 effectId 对应；Client track 填 0</summary>
        public int EffectId;
        /// <summary>float 参数：伤害倍率 / 位移距离 / 音量 / 范围系数</summary>
        public float FloatParam;
        /// <summary>int 参数：BuffId / VfxId / AnimId / 弹道配置 Id</summary>
        public int IntParam;
        /// <summary>目标范围形状</summary>
        public SkillTargetShape TargetShape;
        /// <summary>AoE 半径（米），单目标时忽略</summary>
        public float Radius;
        /// <summary>AoECone 半角（度），其他形状忽略</summary>
        public float Angle;
    }
}
