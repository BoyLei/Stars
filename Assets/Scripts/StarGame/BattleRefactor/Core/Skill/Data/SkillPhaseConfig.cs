using System;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能阶段配置 — 由 Timeline 工具导出，运行时只读。
    /// <para>
    /// 一个技能可拥有多个阶段（前摇 / 施法 / 后摇），每个阶段对应一个
    /// <see cref="SkillPhaseConfig"/> 实例，交由 <see cref="SkillPhaseRunner"/> 驱动。
    /// </para>
    /// </summary>
    public sealed class SkillPhaseConfig
    {
        /// <summary>对应 SkillInfo.skillId</summary>
        public readonly int SkillId;
        /// <summary>阶段索引（0 = 第一阶段）</summary>
        public readonly int PhaseIndex;
        /// <summary>基准总帧数（未经 speedMultiplier 缩放）</summary>
        public readonly int TotalFrames;
        /// <summary>是否允许被打断</summary>
        public readonly bool IsInterruptible;
        /// <summary>帧事件列表，须按 <see cref="SkillFrameEvent.Frame"/> 升序</summary>
        public readonly SkillFrameEvent[] Events;
        /// <summary>输入等待节点列表，须按 <see cref="SkillInputGate.Frame"/> 升序</summary>
        public readonly SkillInputGate[] InputGates;
        /// <summary>
        /// 自然结束后自动转场的阶段索引。<br/>
        /// -1 = 技能结束；>= 0 = 衔接下一阶段（如前摇→施法→后摇的自动链）
        /// </summary>
        public readonly int NextPhaseIndex;

        public SkillPhaseConfig(
            int skillId,
            int phaseIndex,
            int totalFrames,
            bool isInterruptible,
            SkillFrameEvent[] events,
            SkillInputGate[] inputGates = null,
            int nextPhaseIndex = -1)
        {
            SkillId = skillId;
            PhaseIndex = phaseIndex;
            TotalFrames = totalFrames;
            IsInterruptible = isInterruptible;
            Events = events ?? Array.Empty<SkillFrameEvent>();
            InputGates = inputGates ?? Array.Empty<SkillInputGate>();
            NextPhaseIndex = nextPhaseIndex;
        }
    }
}
