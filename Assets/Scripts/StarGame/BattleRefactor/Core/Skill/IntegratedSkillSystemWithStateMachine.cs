using StarGame.BattleRefactor.Player;
using UnityEngine;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 集成示例：玩家状态机 + 技能系统。
    /// <para>
    /// 展示如何在完整的技能释放工作流中使用 IPlayerStateMachine。
    /// </para>
    /// </summary>
    public sealed class IntegratedSkillSystemWithStateMachine : MonoBehaviour
    {
        // ── 数据 ────────────────────────────────────────

        private ulong _playerId;
        private IPlayerStateMachine _playerStateMachine;
        private SkillContext _cachedContext = new SkillContext();

        // ── 生命周期 ────────────────────────────────────

        public void Initialize(ulong playerId)
        {
            _playerId = playerId;
            _playerStateMachine = new SimplePlayerStateMachine(playerId);

            Debug.Log($"[IntegratedSkillSystem] Initialized for player {playerId}");
            Debug.Log($"[IntegratedSkillSystem] State machine: {_playerStateMachine}");
        }

        // ── 核心方法 ────────────────────────────────────

        /// <summary>
        /// 请求释放技能（带状态检查）。
        /// </summary>
        public bool TryRequestSkill(int skillId, ulong targetId, Vector3 targetPos)
        {
            if (_playerStateMachine == null)
            {
                Debug.LogError("[IntegratedSkillSystem] State machine not initialized");
                return false;
            }

            // ── 1. 检查玩家是否可以释放技能 ────────────
            if (!_playerStateMachine.CanAction())
            {
                var currentState = _playerStateMachine.GetCurrentState();
                Debug.LogWarning(
                    $"[IntegratedSkillSystem] Skill request rejected: " +
                    $"player in {currentState} state, cannot act");
                return false;
            }

            // ── 2. 检查玩家是否被控制 ──────────────────
            if (_playerStateMachine.IsControlled())
            {
                Debug.LogWarning(
                    $"[IntegratedSkillSystem] Skill request rejected: " +
                    $"player is controlled (state: {_playerStateMachine.GetCurrentState()})");
                return false;
            }

            // ── 3. 检查玩家是否死亡 ────────────────────
            if (_playerStateMachine.IsDead())
            {
                Debug.LogWarning(
                    $"[IntegratedSkillSystem] Skill request rejected: player is dead");
                return false;
            }

            // ── 4. 所有检查都通过，执行技能 ─────────────
            return CastSkill(skillId, targetId, targetPos);
        }

        /// <summary>
        /// 执行技能释放。
        /// </summary>
        private bool CastSkill(int skillId, ulong targetId, Vector3 targetPos)
        {
            if (skillId <= 0)
            {
                Debug.LogError($"[IntegratedSkillSystem] Invalid skill ID: {skillId}");
                return false;
            }

            try
            {
                // ── 1. 准备上下文（包含状态机）──────────
                PrepareContext(_playerId, skillId, targetId, targetPos);

                // ── 2. 创建执行器 ──────────────────────
                ISkillExecutor executor = SkillExecutorFactory.CreateExecutor(skillId);
                if (executor == null)
                {
                    Debug.LogError(
                        $"[IntegratedSkillSystem] Failed to create executor for skill {skillId}");
                    return false;
                }

                // ── 3. 通知状态机：技能开始 ──────────────
                _playerStateMachine.OnSkillStart(skillId);

                // ── 4. 执行技能 ──────────────────────────
                executor.Execute(_cachedContext);

                Debug.Log(
                    $"[IntegratedSkillSystem] Skill {skillId} executed successfully " +
                    $"for player {_playerId}");

                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError(
                    $"[IntegratedSkillSystem] Skill execution error: {ex.Message}\n{ex.StackTrace}");

                // ── 出错时，确保恢复状态 ────────────────
                _playerStateMachine.OnSkillEnd(skillId);
                return false;
            }
        }

        // ── 辅助方法 ────────────────────────────────────

        /// <summary>
        /// 准备技能执行上下文。
        /// </summary>
        private void PrepareContext(ulong casterId, int skillId, ulong targetId, Vector3 targetPos)
        {
            _cachedContext.CasterId = casterId;
            _cachedContext.SkillId = skillId;
            _cachedContext.TargetId = targetId;
            _cachedContext.CasterPosition = transform.position;
            _cachedContext.TargetPosition = targetPos;
            _cachedContext.Level = 1;
            _cachedContext.PlayerStateMachine = _playerStateMachine;  // ← 关键：传入状态机
        }

        // ── 状态转换方法 ────────────────────────────────

        /// <summary>
        /// 玩家开始行走。
        /// </summary>
        public void OnPlayerStartWalk()
        {
            _playerStateMachine?.EnterState(PlayerActionState.Walk);
            Debug.Log($"[IntegratedSkillSystem] Player {_playerId} started walking");
        }

        /// <summary>
        /// 玩家停止行走。
        /// </summary>
        public void OnPlayerStopWalk()
        {
            _playerStateMachine?.ExitState(PlayerActionState.Walk);
            Debug.Log($"[IntegratedSkillSystem] Player {_playerId} stopped walking");
        }

        /// <summary>
        /// 玩家开始奔跑。
        /// </summary>
        public void OnPlayerStartRun()
        {
            _playerStateMachine?.EnterState(PlayerActionState.Run);
            Debug.Log($"[IntegratedSkillSystem] Player {_playerId} started running");
        }

        /// <summary>
        /// 玩家被击晕。
        /// </summary>
        public void OnPlayerStunned(float duration)
        {
            _playerStateMachine?.EnterState(PlayerActionState.Stunned);
            Debug.Log(
                $"[IntegratedSkillSystem] Player {_playerId} stunned for {duration} seconds");
        }

        /// <summary>
        /// 玩家受到控制效果。
        /// </summary>
        public void OnPlayerControlled(PlayerActionState controlState)
        {
            _playerStateMachine?.EnterState(controlState);
            Debug.Log(
                $"[IntegratedSkillSystem] Player {_playerId} controlled: {controlState}");
        }

        /// <summary>
        /// 玩家恢复（从所有控制效果）。
        /// </summary>
        public void OnPlayerRecovered()
        {
            _playerStateMachine?.ForceChangeState(PlayerActionState.Idle);
            Debug.Log($"[IntegratedSkillSystem] Player {_playerId} recovered");
        }

        /// <summary>
        /// 玩家死亡。
        /// </summary>
        public void OnPlayerDeath()
        {
            _playerStateMachine?.EnterState(PlayerActionState.Dead);
            Debug.Log($"[IntegratedSkillSystem] Player {_playerId} died");
        }

        // ── 查询方法 ────────────────────────────────────

        /// <summary>
        /// 获取玩家当前状态（用于 UI 显示）。
        /// </summary>
        public PlayerActionState GetPlayerState()
        {
            return _playerStateMachine?.GetCurrentState() ?? PlayerActionState.Idle;
        }

        /// <summary>
        /// 获取状态机（用于外部查询）。
        /// </summary>
        public IPlayerStateMachine GetStateMachine()
        {
            return _playerStateMachine;
        }

        /// <summary>
        /// 打印玩家当前状态（调试用）。
        /// </summary>
        public void DebugPrintState()
        {
            if (_playerStateMachine == null)
            {
                Debug.Log("[IntegratedSkillSystem] State machine not initialized");
                return;
            }

            var state = _playerStateMachine.GetCurrentState();
            var canAction = _playerStateMachine.CanAction();
            var isControlled = _playerStateMachine.IsControlled();
            var isDead = _playerStateMachine.IsDead();

            Debug.Log(
                $"[IntegratedSkillSystem] Player {_playerId} State:\n" +
                $"  Current State: {state}\n" +
                $"  Can Action: {canAction}\n" +
                $"  Is Controlled: {isControlled}\n" +
                $"  Is Dead: {isDead}");
        }
    }

    // ════════════════════════════════════════════════════════════
    // 示例：状态感知的技能执行器
    // ════════════════════════════════════════════════════════════

    /// <summary>
    /// 示例：通用状态感知执行器。
    /// <para>
    /// 检查玩家状态，然后决定是否执行技能。
    /// </para>
    /// </summary>
    [CustomSkill(1001)]
    public sealed class StateAwareSkillExecutor : ISkillExecutor
    {
        public void Execute(SkillContext context)
        {
            // ── 1. 获取状态机（防守式）──────────────────
            var machine = context.PlayerStateMachine ?? new NullPlayerStateMachine();

            // ── 2. 日志记录 ──────────────────────────────
            Debug.Log(
                $"[StateAwareSkill] Executing skill {context.SkillId} " +
                $"for entity {context.CasterId}");
            Debug.Log(
                $"[StateAwareSkill] Current state: {machine.GetCurrentState()}, " +
                $"Can act: {machine.CanAction()}, " +
                $"Controlled: {machine.IsControlled()}");

            // ── 3. 执行前检查 ──────────────────────────
            if (machine.IsControlled())
            {
                Debug.Log("[StateAwareSkill] Cannot execute: player is controlled");
                return;
            }

            // ── 4. 执行技能逻辑 ────────────────────────
            machine.OnSkillStart(context.SkillId);

            try
            {
                // 模拟技能执行
                ExecuteSkillEffect(context);
                Debug.Log($"[StateAwareSkill] Skill {context.SkillId} executed successfully");
            }
            finally
            {
                machine.OnSkillEnd(context.SkillId);
                Debug.Log(
                    $"[StateAwareSkill] Skill {context.SkillId} ended, " +
                    $"returning to: {machine.GetCurrentState()}");
            }
        }

        private void ExecuteSkillEffect(SkillContext context)
        {
            // 模拟技能执行
            Debug.Log($"  → Casting skill {context.SkillId}");
            Debug.Log($"  → Target: {context.TargetId}");
            Debug.Log($"  → Position: {context.TargetPosition}");
        }
    }
}
