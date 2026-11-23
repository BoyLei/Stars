namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 示例：亚索 Q 技能执行器（斗剑术）。
    /// <para>
    /// 特殊逻辑：
    /// <list type="bullet">
    ///   <item>第 1-2 次 Q：普通斜击</item>
    ///   <item>第 3 次 Q：释放旋风斩（龙卷风）</item>
    ///   <item>移动后重置计数</item>
    /// </list>
    /// </para>
    /// </summary>
    [CustomSkill(101)]  // 技能 ID = 101（示例）
    public class YasuoQExecutor : ISkillExecutor
    {
        // 同一实体的 Q 使用计数（需要外部维护）
        private int _qCount = 0;

        /// <summary>
        /// 执行亚索 Q 技能。
        /// </summary>
        public void Execute(SkillContext context)
        {
            _qCount++;

            if (_qCount < 3)
            {
                // 普通斜击（通用逻辑）
                ExecuteNormalSlash(context);
            }
            else
            {
                // 旋风斩（特殊逻辑）
                ExecuteTornadoSlash(context);
                _qCount = 0;  // 重置计数
            }
        }

        /// <summary>
        /// 普通斜击逻辑。
        /// </summary>
        private void ExecuteNormalSlash(SkillContext context)
        {
            // TODO: 实现普通斜击
            // - 播放攻击动画
            // - 创建剑气投射物
            // - 造成伤害
            UnityEngine.Debug.Log($"[YasuoQ] Normal slash #{_qCount}");
        }

        /// <summary>
        /// 旋风斩逻辑（第 3 次）。
        /// </summary>
        private void ExecuteTornadoSlash(SkillContext context)
        {
            // TODO: 实现旋风斩
            // - 播放旋转动画
            // - 生成龙卷风投射物
            // - 击飞敌人
            // - 造成额外伤害
            UnityEngine.Debug.Log($"[YasuoQ] Tornado slash! Knockup!");
        }

        /// <summary>
        /// 重置 Q 计数（在移动等事件时调用）。
        /// </summary>
        public void ResetQCount()
        {
            _qCount = 0;
        }
    }

    /// <summary>
    /// 示例：阿卡丽 E 技能执行器（影舞）。
    /// <para>
    /// 特殊逻辑：
    /// <list type="bullet">
    ///   <item>第 1 次 E：生成影分身，阿卡丽闪现</item>
    ///   <item>第 2 次 E：与影分身交换位置</item>
    /// </list>
    /// </para>
    /// </summary>
    [CustomSkill(102)]  // 技能 ID = 102（示例）
    public class AkaliEExecutor : ISkillExecutor
    {
        // 记录当前的影分身实体
        private object _shadowClone = null;

        /// <summary>
        /// 执行阿卡丽 E 技能。
        /// </summary>
        public void Execute(SkillContext context)
        {
            if (_shadowClone == null)
            {
                // 第 1 次：创建影分身
                ExecuteFirstE(context);
            }
            else
            {
                // 第 2 次：交换位置
                ExecuteSecondE(context);
                _shadowClone = null;
            }
        }

        /// <summary>
        /// 第 1 次 E：创建影分身。
        /// </summary>
        private void ExecuteFirstE(SkillContext context)
        {
            // TODO: 实现影分身逻辑
            // - 在当前位置创建影分身实体
            // - 影分身自动移动到目标位置
            // - 阿卡丽闪现到目标位置
            // - 造成伤害

            UnityEngine.Debug.Log("[AkaliE] Created shadow clone, dashed to target");
            _shadowClone = new object();  // 实际应该是真实的 Entity 引用
        }

        /// <summary>
        /// 第 2 次 E：与影分身交换位置。
        /// </summary>
        private void ExecuteSecondE(SkillContext context)
        {
            // TODO: 实现交换逻辑
            // - 与影分身位置交换
            // - 销毁影分身

            UnityEngine.Debug.Log("[AkaliE] Swapped position with shadow clone");
        }
    }

    /// <summary>
    /// 示例：劲夫 E 技能执行器（古拉顿的印记）。
    /// <para>
    /// 特殊逻辑：
    /// <list type="bullet">
    ///   <item>第 1 次 E：投掷镰刀，标记敌人</item>
    ///   <item>第 2 次 E（有标记）：扑向目标，造成额外伤害</item>
    /// </list>
    /// </para>
    /// </summary>
    [CustomSkill(103)]  // 技能 ID = 103（示例）
    public class RengarEExecutor : ISkillExecutor
    {
        // 记录标记的目标 ID
        private ulong _markedTargetId = 0;

        /// <summary>
        /// 执行劲夫 E 技能。
        /// </summary>
        public void Execute(SkillContext context)
        {
            if (_markedTargetId == 0)
            {
                // 分支 A：投掷镰刀
                ExecuteThrowScythe(context);
            }
            else
            {
                // 分支 B：扑向标记目标
                ExecuteLeap(context);
                _markedTargetId = 0;
            }
        }

        /// <summary>
        /// 投掷镰刀，标记敌人。
        /// </summary>
        private void ExecuteThrowScythe(SkillContext context)
        {
            // TODO: 实现镰刀投掷逻辑
            // - 创建镰刀投射物
            // - 命中敌人时标记（设置 _markedTargetId）

            UnityEngine.Debug.Log("[RengarE] Threw scythe, marking target");
            _markedTargetId = context.TargetId;  // 标记目标
        }

        /// <summary>
        /// 扑向标记目标，造成额外伤害。
        /// </summary>
        private void ExecuteLeap(SkillContext context)
        {
            // TODO: 实现扑跃逻辑
            // - 劲夫快速移动到标记目标
            // - 造成 2 倍伤害
            // - 清除标记

            UnityEngine.Debug.Log($"[RengarE] Leaped to target {_markedTargetId}, 2x damage!");
        }
    }
}
