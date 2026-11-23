using StarGame.BattleRefactor.Player;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能执行器接口。
    /// <para>
    /// 所有自定义技能执行器必须实现此接口。
    /// </para>
    /// </summary>
    public interface ISkillExecutor
    {
        /// <summary>
        /// 执行技能。
        /// </summary>
        /// <param name="context">技能执行上下文</param>
        void Execute(SkillContext context);
    }

    /// <summary>
    /// 技能执行上下文。
    /// <para>
    /// 提供技能执行所需的信息（释放者、目标、参数等）。
    /// </para>
    /// </summary>
    public class SkillContext
    {
        /// <summary>
        /// 释放技能的实体 ID
        /// </summary>
        public ulong CasterId { get; set; }

        /// <summary>
        /// 目标实体 ID
        /// </summary>
        public ulong TargetId { get; set; }

        /// <summary>
        /// 技能 ID
        /// </summary>
        public int SkillId { get; set; }

        /// <summary>
        /// 技能等级（如果支持等级系统）
        /// </summary>
        public int Level { get; set; } = 1;

        /// <summary>
        /// 释放位置
        /// </summary>
        public UnityEngine.Vector3 CasterPosition { get; set; }

        /// <summary>
        /// 目标位置
        /// </summary>
        public UnityEngine.Vector3 TargetPosition { get; set; }

        /// <summary>
        /// 额外的自定义参数
        /// </summary>
        public System.Collections.Generic.Dictionary<string, object> CustomParams { get; set; }
            = new System.Collections.Generic.Dictionary<string, object>();

        /// <summary>
        /// 释放者的玩家状态机（可选）
        /// <para>
        /// 如果设置，执行器可以查询或修改玩家的状态。
        /// 如果未设置，应该使用 NullPlayerStateMachine。
        /// </para>
        /// </summary>
        public IPlayerStateMachine PlayerStateMachine { get; set; }

        /// <summary>
        /// 处理技能帧事件（由执行器调用）
        /// </summary>
        public virtual void OnFrameEvent(SkillFrameEvent evt)
        {
            // 骨架方法，具体实现由继承者提供
        }
    }
}
