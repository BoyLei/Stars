namespace StarGame.BattleRefactor.Player
{
    /// <summary>
    /// 玩家动作状态枚举。
    /// <para>
    /// 定义玩家在战斗中可能处于的所有动作状态。
    /// </para>
    /// </summary>
    public enum PlayerActionState
    {
        /// <summary>
        /// 空闲状态（可以接收任何输入）
        /// </summary>
        Idle = 0,

        /// <summary>
        /// 行走状态
        /// </summary>
        Walk = 1,

        /// <summary>
        /// 奔跑状态
        /// </summary>
        Run = 2,

        /// <summary>
        /// 释放技能状态（主技能）
        /// </summary>
        InSkill = 3,

        /// <summary>
        /// 被击晕状态（无法操作）
        /// </summary>
        Stunned = 4,

        /// <summary>
        /// 禁用状态（无法操作但可以接收伤害）
        /// </summary>
        Disabled = 5,

        /// <summary>
        /// 死亡状态
        /// </summary>
        Dead = 6,

        /// <summary>
        /// 与 NPC 交互状态
        /// </summary>
        NpcInteract = 7,

        /// <summary>
        /// 释放被动技能/Buff 状态
        /// </summary>
        InPassive = 8,

        /// <summary>
        /// 受到控制效果状态（击飞、击退等）
        /// </summary>
        ControlledEffect = 9,

        /// <summary>
        /// 未定义状态
        /// </summary>
        Unknown = -1
    }

    /// <summary>
    /// 玩家状态机接口。
    /// <para>
    /// 负责管理玩家当前的动作状态，并提供状态查询和转换的接口。
    /// 技能系统通过此接口了解玩家的状态，从而做出相应的反应。
    /// </para>
    /// </summary>
    public interface IPlayerStateMachine
    {
        /// <summary>
        /// 获取当前玩家动作状态。
        /// </summary>
        PlayerActionState GetCurrentState();

        /// <summary>
        /// 检查玩家是否处于指定状态。
        /// </summary>
        /// <param name="state">要检查的状态</param>
        /// <returns>是否处于该状态</returns>
        bool IsInState(PlayerActionState state);

        /// <summary>
        /// 进入指定状态。
        /// </summary>
        /// <param name="state">要进入的状态</param>
        /// <remarks>
        /// 如果玩家已在该状态中，此方法应该是幂等的（无副作用）。
        /// </remarks>
        void EnterState(PlayerActionState state);

        /// <summary>
        /// 离开指定状态。
        /// </summary>
        /// <param name="state">要离开的状态</param>
        /// <returns>是否成功离开（true 表示玩家确实在该状态）</returns>
        bool ExitState(PlayerActionState state);

        /// <summary>
        /// 强制转换到指定状态（覆盖当前状态）。
        /// </summary>
        /// <param name="state">目标状态</param>
        void ForceChangeState(PlayerActionState state);

        /// <summary>
        /// 检查玩家是否可以进行行动（能否释放技能）。
        /// </summary>
        /// <returns>true 表示可以行动（Idle / Walk / Run 状态）</returns>
        bool CanAction();

        /// <summary>
        /// 检查玩家是否受到控制效果（被击晕、击飞等）。
        /// </summary>
        /// <returns>true 表示被控制</returns>
        bool IsControlled();

        /// <summary>
        /// 检查玩家是否已死亡。
        /// </summary>
        bool IsDead();

        /// <summary>
        /// 当玩家进入技能状态时调用。
        /// </summary>
        /// <param name="skillId">技能 ID</param>
        void OnSkillStart(int skillId);

        /// <summary>
        /// 当玩家离开技能状态时调用。
        /// </summary>
        /// <param name="skillId">技能 ID</param>
        void OnSkillEnd(int skillId);

        /// <summary>
        /// 获取玩家的实体 ID（用于日志和调试）。
        /// </summary>
        ulong GetEntityId();
    }
}
