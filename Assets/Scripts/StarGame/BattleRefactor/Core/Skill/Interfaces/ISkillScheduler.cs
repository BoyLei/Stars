namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 单个实体的技能调度器接口（排队 / 打断 / CD 检测）。
    /// <para>
    /// 对应现有 SkillController + SkillDispatcher 的调度职责。
    /// 当前只定义接口契约，实现留在 Phase 3（SkillPhaseRunner 稳定后）。
    /// </para>
    /// </summary>
    public interface ISkillScheduler
    {
        SkillRunnerState ActiveState { get; }
        /// <summary>当前活跃技能 Id，无技能时为 0</summary>
        int ActiveSkillId { get; }

        /// <summary>
        /// 请求使用技能（走服务器确认流程）。
        /// 返回 <c>false</c>：CD 中 / 当前技能不可打断。
        /// </summary>
        bool RequestUseSkill(int skillId, ISkillExecutionContext context);

        /// <summary>服务器回包：技能阶段确认开始</summary>
        void OnServerSkillStart(int skillId, int serverStartFrame);

        /// <summary>服务器回包：技能阶段确认结束</summary>
        void OnServerSkillEnd(int skillId);

        /// <summary>
        /// 服务器权威效果回包到达，转发给当前活跃 Runner。
        /// </summary>
        void OnServerEffect(int skillId, int effectId, int serverFrame);

        /// <summary>
        /// 玩家提供连招 / 蓄力输入，转发给当前活跃 Runner 的
        /// <see cref="ISkillRunner.TryProvideInput"/>。
        /// </summary>
        bool TryProvideInput(int inputData);

        /// <summary>每帧推进，由 BattleWorld.Tick 统一驱动</summary>
        void Tick(float deltaTime);

        /// <summary>强制取消当前技能（死亡 / 服务器踢出）</summary>
        void ForceCancel();
    }
}
