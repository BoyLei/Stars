using System;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 标记一个类为特定技能的自定义执行器。
    /// <para>
    /// 使用此特性的类必须实现 <see cref="ISkillExecutor"/> 接口。
    /// 在启动时，<see cref="SkillExecutorFactory"/> 会自动扫描并注册所有带此特性的类。
    /// </para>
    /// <example>
    /// <code>
    /// [CustomSkill(101)]
    /// public class YasuoQExecutor : ISkillExecutor
    /// {
    ///     public void Execute(SkillContext context) { }
    /// }
    /// </code>
    /// </example>
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public class CustomSkillAttribute : Attribute
    {
        /// <summary>
        /// 技能 ID。该类处理此 ID 对应的技能。
        /// </summary>
        public int SkillId { get; }

        /// <summary>
        /// 初始化特性。
        /// </summary>
        /// <param name="skillId">技能 ID</param>
        public CustomSkillAttribute(int skillId)
        {
            SkillId = skillId;
        }
    }
}
