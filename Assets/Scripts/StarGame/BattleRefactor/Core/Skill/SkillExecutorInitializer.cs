using UnityEngine;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能执行器系统的初始化器。
    /// <para>
    /// 在游戏启动时自动调用 SkillExecutorFactory.Initialize()，
    /// 扫描并注册所有 [CustomSkill] 标记的执行器。
    /// </para>
    /// </summary>
    public sealed class SkillExecutorInitializer : MonoBehaviour
    {
        private static bool _initialized = false;

        /// <summary>
        /// Unity 生命周期：在运行时加载时调用。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnRuntimeInitialize()
        {
            if (_initialized)
                return;

            _initialized = true;

            // 初始化工厂（自动扫描并注册所有 [CustomSkill] 执行器）
            SkillExecutorFactory.Initialize();

            Debug.Log("[SkillExecutorInitializer] SkillExecutor system initialized");
        }
    }
}
