using UnityEngine;

namespace StarGame.BattleRefactor.Player
{
    /// <summary>
    /// 简单的玩家状态机实现。
    /// <para>
    /// 提供基础的状态管理功能，易于测试和扩展。
    /// </para>
    /// </summary>
    public sealed class SimplePlayerStateMachine : IPlayerStateMachine
    {
        // ── 数据 ────────────────────────────────────────

        private readonly ulong _entityId;
        private PlayerActionState _currentState = PlayerActionState.Idle;
        private int _skillIdInProgress = 0;

        // ── 构造函数 ────────────────────────────────────

        /// <summary>
        /// 创建一个新的玩家状态机。
        /// </summary>
        /// <param name="entityId">玩家实体 ID</param>
        public SimplePlayerStateMachine(ulong entityId)
        {
            _entityId = entityId;
            Debug.Log($"[SimplePlayerStateMachine] Created for entity {entityId}");
        }

        // ── 核心方法 ────────────────────────────────────

        public PlayerActionState GetCurrentState()
        {
            return _currentState;
        }

        public bool IsInState(PlayerActionState state)
        {
            return _currentState == state;
        }

        public void EnterState(PlayerActionState state)
        {
            if (_currentState == state)
                return;  // 幂等操作

            var previousState = _currentState;
            _currentState = state;

            Debug.Log($"[SimplePlayerStateMachine] Entity {_entityId}: {previousState} → {state}");
        }

        public bool ExitState(PlayerActionState state)
        {
            if (_currentState != state)
                return false;

            _currentState = PlayerActionState.Idle;
            Debug.Log($"[SimplePlayerStateMachine] Entity {_entityId}: Exited {state}");
            return true;
        }

        public void ForceChangeState(PlayerActionState state)
        {
            _currentState = state;
            Debug.Log($"[SimplePlayerStateMachine] Entity {_entityId}: Force changed to {state}");
        }

        // ── 查询方法 ────────────────────────────────────

        public bool CanAction()
        {
            return _currentState == PlayerActionState.Idle
                || _currentState == PlayerActionState.Walk
                || _currentState == PlayerActionState.Run;
        }

        public bool IsControlled()
        {
            return _currentState == PlayerActionState.Stunned
                || _currentState == PlayerActionState.ControlledEffect
                || _currentState == PlayerActionState.Disabled;
        }

        public bool IsDead()
        {
            return _currentState == PlayerActionState.Dead;
        }

        // ── 技能相关 ────────────────────────────────────

        public void OnSkillStart(int skillId)
        {
            _skillIdInProgress = skillId;
            _currentState = PlayerActionState.InSkill;
            Debug.Log($"[SimplePlayerStateMachine] Entity {_entityId}: Skill {skillId} started");
        }

        public void OnSkillEnd(int skillId)
        {
            if (_skillIdInProgress != skillId)
            {
                Debug.LogWarning(
                    $"[SimplePlayerStateMachine] Skill end mismatch: " +
                    $"expected {_skillIdInProgress}, got {skillId}");
            }

            _skillIdInProgress = 0;
            _currentState = PlayerActionState.Idle;
            Debug.Log($"[SimplePlayerStateMachine] Entity {_entityId}: Skill {skillId} ended");
        }

        public ulong GetEntityId()
        {
            return _entityId;
        }

        // ── 调试方法 ────────────────────────────────────

        /// <summary>
        /// 获取当前状态的字符串描述（用于调试）。
        /// </summary>
        public override string ToString()
        {
            return $"Entity={_entityId}, State={_currentState}, InSkill={_skillIdInProgress}";
        }
    }

    /// <summary>
    /// 调试用的 Null 状态机（所有操作都是无操作）。
    /// </summary>
    public sealed class NullPlayerStateMachine : IPlayerStateMachine
    {
        public PlayerActionState GetCurrentState() => PlayerActionState.Idle;
        public bool IsInState(PlayerActionState state) => state == PlayerActionState.Idle;
        public void EnterState(PlayerActionState state) { }
        public bool ExitState(PlayerActionState state) => true;
        public void ForceChangeState(PlayerActionState state) { }
        public bool CanAction() => true;
        public bool IsControlled() => false;
        public bool IsDead() => false;
        public void OnSkillStart(int skillId) { }
        public void OnSkillEnd(int skillId) { }
        public ulong GetEntityId() => 0;
    }
}
