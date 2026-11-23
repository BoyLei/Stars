using NUnit.Framework;

namespace StarGame.BattleRefactor.Player.Tests
{
    /// <summary>
    /// 玩家状态机单元测试
    /// </summary>
    public sealed class PlayerStateMachineTests
    {
        private SimplePlayerStateMachine _stateMachine;
        private const ulong TestEntityId = 1001;

        [SetUp]
        public void Setup()
        {
            _stateMachine = new SimplePlayerStateMachine(TestEntityId);
        }

        // ── 测试：基本状态转换 ──────────────────────────

        [Test]
        public void GetCurrentState_InitialStateIsIdle()
        {
            // Act
            var state = _stateMachine.GetCurrentState();

            // Assert
            Assert.AreEqual(PlayerActionState.Idle, state);
        }

        [Test]
        public void EnterState_ShouldChangeState()
        {
            // Act
            _stateMachine.EnterState(PlayerActionState.Walk);

            // Assert
            Assert.AreEqual(PlayerActionState.Walk, _stateMachine.GetCurrentState());
        }

        [Test]
        public void EnterState_TwiceWithSameState_ShouldBeIdempotent()
        {
            // Act
            _stateMachine.EnterState(PlayerActionState.Walk);
            _stateMachine.EnterState(PlayerActionState.Walk);

            // Assert
            Assert.AreEqual(PlayerActionState.Walk, _stateMachine.GetCurrentState());
        }

        [Test]
        public void ExitState_ShouldReturnTrueAndChangeToIdle()
        {
            // Arrange
            _stateMachine.EnterState(PlayerActionState.Run);

            // Act
            var result = _stateMachine.ExitState(PlayerActionState.Run);

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(PlayerActionState.Idle, _stateMachine.GetCurrentState());
        }

        [Test]
        public void ExitState_WithWrongState_ShouldReturnFalse()
        {
            // Arrange
            _stateMachine.EnterState(PlayerActionState.Walk);

            // Act
            var result = _stateMachine.ExitState(PlayerActionState.Run);

            // Assert
            Assert.IsFalse(result);
            Assert.AreEqual(PlayerActionState.Walk, _stateMachine.GetCurrentState());
        }

        [Test]
        public void ForceChangeState_ShouldOverrideCurrent()
        {
            // Arrange
            _stateMachine.EnterState(PlayerActionState.InSkill);

            // Act
            _stateMachine.ForceChangeState(PlayerActionState.Stunned);

            // Assert
            Assert.AreEqual(PlayerActionState.Stunned, _stateMachine.GetCurrentState());
        }

        // ── 测试：IsInState 查询 ────────────────────────

        [Test]
        public void IsInState_WithCorrectState_ShouldReturnTrue()
        {
            // Arrange
            _stateMachine.EnterState(PlayerActionState.Walk);

            // Act & Assert
            Assert.IsTrue(_stateMachine.IsInState(PlayerActionState.Walk));
            Assert.IsFalse(_stateMachine.IsInState(PlayerActionState.Run));
        }

        // ── 测试：CanAction 查询 ────────────────────────

        [Test]
        public void CanAction_InIdleOrWalkOrRun_ShouldReturnTrue()
        {
            // Idle
            _stateMachine.EnterState(PlayerActionState.Idle);
            Assert.IsTrue(_stateMachine.CanAction());

            // Walk
            _stateMachine.EnterState(PlayerActionState.Walk);
            Assert.IsTrue(_stateMachine.CanAction());

            // Run
            _stateMachine.EnterState(PlayerActionState.Run);
            Assert.IsTrue(_stateMachine.CanAction());
        }

        [Test]
        public void CanAction_InInSkillOrStunned_ShouldReturnFalse()
        {
            // InSkill
            _stateMachine.EnterState(PlayerActionState.InSkill);
            Assert.IsFalse(_stateMachine.CanAction());

            // Stunned
            _stateMachine.EnterState(PlayerActionState.Stunned);
            Assert.IsFalse(_stateMachine.CanAction());

            // Dead
            _stateMachine.EnterState(PlayerActionState.Dead);
            Assert.IsFalse(_stateMachine.CanAction());
        }

        // ── 测试：IsControlled 查询 ─────────────────────

        [Test]
        public void IsControlled_InStunnedOrControlledEffect_ShouldReturnTrue()
        {
            // Stunned
            _stateMachine.EnterState(PlayerActionState.Stunned);
            Assert.IsTrue(_stateMachine.IsControlled());

            // ControlledEffect
            _stateMachine.EnterState(PlayerActionState.ControlledEffect);
            Assert.IsTrue(_stateMachine.IsControlled());

            // Disabled
            _stateMachine.EnterState(PlayerActionState.Disabled);
            Assert.IsTrue(_stateMachine.IsControlled());
        }

        [Test]
        public void IsControlled_InIdleOrWalk_ShouldReturnFalse()
        {
            // Idle
            _stateMachine.EnterState(PlayerActionState.Idle);
            Assert.IsFalse(_stateMachine.IsControlled());

            // Walk
            _stateMachine.EnterState(PlayerActionState.Walk);
            Assert.IsFalse(_stateMachine.IsControlled());
        }

        // ── 测试：IsDead 查询 ──────────────────────────

        [Test]
        public void IsDead_InDeadState_ShouldReturnTrue()
        {
            // Act
            _stateMachine.EnterState(PlayerActionState.Dead);

            // Assert
            Assert.IsTrue(_stateMachine.IsDead());
        }

        [Test]
        public void IsDead_NotInDeadState_ShouldReturnFalse()
        {
            // Assert (初始状态是 Idle)
            Assert.IsFalse(_stateMachine.IsDead());
        }

        // ── 测试：技能生命周期 ──────────────────────────

        [Test]
        public void OnSkillStart_ShouldChangeToInSkillState()
        {
            // Act
            _stateMachine.OnSkillStart(101);

            // Assert
            Assert.AreEqual(PlayerActionState.InSkill, _stateMachine.GetCurrentState());
        }

        [Test]
        public void OnSkillEnd_ShouldChangeBackToIdle()
        {
            // Arrange
            _stateMachine.OnSkillStart(101);

            // Act
            _stateMachine.OnSkillEnd(101);

            // Assert
            Assert.AreEqual(PlayerActionState.Idle, _stateMachine.GetCurrentState());
        }

        [Test]
        public void OnSkillEnd_WithMismatchedSkillId_ShouldStillReturnToIdle()
        {
            // Arrange
            _stateMachine.OnSkillStart(101);

            // Act
            _stateMachine.OnSkillEnd(102);  // 不匹配的技能 ID

            // Assert (应该仍然返回 Idle，但可能有警告)
            Assert.AreEqual(PlayerActionState.Idle, _stateMachine.GetCurrentState());
        }

        // ── 测试：GetEntityId ──────────────────────────

        [Test]
        public void GetEntityId_ShouldReturnInitializedId()
        {
            // Act
            var id = _stateMachine.GetEntityId();

            // Assert
            Assert.AreEqual(TestEntityId, id);
        }

        // ── 测试：NullPlayerStateMachine ──────────────

        [Test]
        public void NullPlayerStateMachine_ShouldAlwaysReturnDefault()
        {
            // Arrange
            var nullMachine = new NullPlayerStateMachine();

            // Act & Assert
            Assert.AreEqual(PlayerActionState.Idle, nullMachine.GetCurrentState());
            Assert.IsTrue(nullMachine.CanAction());
            Assert.IsFalse(nullMachine.IsControlled());
            Assert.IsFalse(nullMachine.IsDead());
            Assert.AreEqual(0UL, nullMachine.GetEntityId());

            // 所有操作都应该是无操作
            nullMachine.EnterState(PlayerActionState.Dead);
            Assert.AreEqual(PlayerActionState.Idle, nullMachine.GetCurrentState());
        }

        // ── 测试：状态转换工作流 ──────────────────────

        [Test]
        public void CompleteWorkflow_IdleToSkillToIdle()
        {
            // Arrange & Act
            Assert.AreEqual(PlayerActionState.Idle, _stateMachine.GetCurrentState());
            Assert.IsTrue(_stateMachine.CanAction());

            // 进入技能
            _stateMachine.OnSkillStart(101);
            Assert.AreEqual(PlayerActionState.InSkill, _stateMachine.GetCurrentState());
            Assert.IsFalse(_stateMachine.CanAction());

            // 技能结束
            _stateMachine.OnSkillEnd(101);
            Assert.AreEqual(PlayerActionState.Idle, _stateMachine.GetCurrentState());
            Assert.IsTrue(_stateMachine.CanAction());
        }

        [Test]
        public void CompleteWorkflow_IdleToStunnedToIdle()
        {
            // 空闲
            Assert.IsTrue(_stateMachine.CanAction());
            Assert.IsFalse(_stateMachine.IsControlled());

            // 被击晕
            _stateMachine.EnterState(PlayerActionState.Stunned);
            Assert.IsFalse(_stateMachine.CanAction());
            Assert.IsTrue(_stateMachine.IsControlled());

            // 恢复
            _stateMachine.ExitState(PlayerActionState.Stunned);
            Assert.IsTrue(_stateMachine.CanAction());
            Assert.IsFalse(_stateMachine.IsControlled());
        }
    }
}
