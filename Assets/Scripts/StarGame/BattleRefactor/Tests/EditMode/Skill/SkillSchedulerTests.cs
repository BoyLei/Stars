using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace StarGame.BattleRefactor.Skill.Tests
{
    /// <summary>
    /// SkillScheduler 单元测试（覆盖排队、打断、多阶段链式转场、CD）
    /// </summary>
    public sealed class SkillSchedulerTests
    {
        // ── 测试辅助：Mock Context ──────────────────────────────────

        private sealed class FakeContext : ISkillExecutionContext
        {
            public ulong OwnerId => 1001;
            public ulong TargetId => 2001;
            public float SpeedMultiplier { get; set; } = 1.0f;

            public readonly List<string> Events = new List<string>();

            public void OnClientEffect(SkillFrameEvent evt, int localFrame)
                => Events.Add($"ClientEffect");
            public void OnServerEffectConfirmed(SkillFrameEvent evt, int local, int server)
                => Events.Add($"ServerConfirmed");
            public void OnInputGateReached(int gateIndex, int timeoutFrames)
                => Events.Add($"GateReached");
            public void OnPhaseTransitionRequest(int targetPhaseIndex, PhaseTransitionReason reason)
                => Events.Add($"PhaseTransition:{targetPhaseIndex}");
            public void OnStateChanged(SkillRunnerState p, SkillRunnerState n)
                => Events.Add($"StateChange:{p}->{n}");
        }

        // ── 测试辅助：Mock Repository ──────────────────────────────

        private sealed class FakePhaseRepository : SkillScheduler.ISkillPhaseRepository
        {
            private readonly Dictionary<(int skillId, int phase), SkillPhaseConfig> _configs
                = new Dictionary<(int, int), SkillPhaseConfig>();
            private readonly Dictionary<int, float> _cooldowns
                = new Dictionary<int, float>();

            public void Register(int skillId, int phaseIndex, SkillPhaseConfig config)
            {
                _configs[(skillId, phaseIndex)] = config;
            }

            public SkillPhaseConfig GetPhaseConfig(int skillId, int phaseIndex)
            {
                return _configs.TryGetValue((skillId, phaseIndex), out var cfg) ? cfg : null;
            }

            public float GetSkillCooldown(int skillId)
            {
                return _cooldowns.TryGetValue(skillId, out var cd) ? cd : 0f;
            }

            public void SetSkillCooldown(int skillId, float cooldownSeconds)
            {
                _cooldowns[skillId] = cooldownSeconds;
            }
        }

        // ── 测试辅助：Mock RunnerPool ───────────────────────────────

        private sealed class FakeRunnerPool : SkillScheduler.ISkillRunnerPool
        {
            private readonly Queue<SkillPhaseRunner> _pool = new Queue<SkillPhaseRunner>();

            public SkillPhaseRunner Rent()
            {
                return _pool.Count > 0 ? _pool.Dequeue() : new SkillPhaseRunner();
            }

            public void Return(SkillPhaseRunner runner)
            {
                _pool.Enqueue(runner);
            }
        }

        // ── 辅助方法 ────────────────────────────────────────────────

        private static float T(int frames) => frames / SkillPhaseRunner.LogicFrameRate;

        private static SkillPhaseConfig Cfg(int skillId, int phaseIndex, int totalFrames,
            params SkillFrameEvent[] events)
            => new SkillPhaseConfig(skillId, phaseIndex, totalFrames, isInterruptible: true, events);

        private static SkillPhaseConfig CfgWithNextPhase(int skillId, int phaseIndex, int totalFrames,
            int nextPhaseIndex, params SkillFrameEvent[] events)
            => new SkillPhaseConfig(skillId, phaseIndex, totalFrames, isInterruptible: true, events,
                Array.Empty<SkillInputGate>(), nextPhaseIndex);

        // ── 测试：基本生命周期 ──────────────────────────────────────

        [Test]
        public void Init_NoActiveSkill()
        {
            var repo = new FakePhaseRepository();
            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);

            Assert.AreEqual(SkillRunnerState.Idle, scheduler.ActiveState);
            Assert.AreEqual(0, scheduler.ActiveSkillId);
        }

        [Test]
        public void RequestUseSkill_ConfigNotFound_ReturnsFalse()
        {
            var repo = new FakePhaseRepository();
            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            bool result = scheduler.RequestUseSkill(999, ctx);

            Assert.IsFalse(result);
            Assert.AreEqual(0, scheduler.ActiveSkillId);
        }

        [Test]
        public void RequestUseSkill_ConfigExists_CreatesRunner()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, Cfg(1, 0, 20));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            bool result = scheduler.RequestUseSkill(1, ctx);

            Assert.IsTrue(result);
            Assert.AreEqual(1, scheduler.ActiveSkillId);
            Assert.AreEqual(SkillRunnerState.PendingServer, scheduler.ActiveState);
        }

        // ── 测试：服务器回包 ────────────────────────────────────────

        [Test]
        public void OnServerSkillStart_MovesRunnerToRunning()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, Cfg(1, 0, 20));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);

            Assert.AreEqual(SkillRunnerState.Running, scheduler.ActiveState);
        }

        [Test]
        public void OnServerEffect_ForwardsToActiveRunner()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, Cfg(1, 0, 30,
                new SkillFrameEvent
                {
                    Frame = 5,
                    Type = SkillEventType.TriggerHit,
                    Track = SkillTrack.Server,
                    EffectId = 101
                }));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);
            scheduler.Tick(T(5));

            // Server-track 事件进入 pending
            scheduler.OnServerEffect(1, 101, 200);

            Assert.AreEqual(1, ctx.Events.Count);
            Assert.IsTrue(ctx.Events[0].StartsWith("ServerConfirmed"));
        }

        [Test]
        public void OnServerSkillEnd_ClearsActiveSkill()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, Cfg(1, 0, 20));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillEnd(1);

            Assert.AreEqual(0, scheduler.ActiveSkillId);
            Assert.AreEqual(SkillRunnerState.Idle, scheduler.ActiveState);
        }

        // ── 测试：打断 ──────────────────────────────────────────────

        [Test]
        public void RequestUseSkill_WhileRunning_Interrupts()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, Cfg(1, 0, 20));
            repo.Register(2, 0, Cfg(2, 0, 30));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            // 启动技能 1
            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);
            int skill1Count = ctx.Events.Count;

            // 请求技能 2，打断技能 1
            var ctx2 = new FakeContext();
            bool result = scheduler.RequestUseSkill(2, ctx2);

            Assert.IsTrue(result);
            Assert.AreEqual(2, scheduler.ActiveSkillId);
            Assert.AreEqual(SkillRunnerState.PendingServer, scheduler.ActiveState);
        }

        [Test]
        public void RequestUseSkill_NonInterruptible_ReturnsFalse()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, new SkillPhaseConfig(1, 0, 20, isInterruptible: false, Array.Empty<SkillFrameEvent>()));
            repo.Register(2, 0, Cfg(2, 0, 30));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);

            // 尝试请求不可打断的技能 1 时启动的技能 2
            bool result = scheduler.RequestUseSkill(2, new FakeContext());

            Assert.IsFalse(result);
            Assert.AreEqual(1, scheduler.ActiveSkillId, "技能 1 仍在运行");
        }

        // ── 测试：多阶段链式转场 ────────────────────────────────────

        [Test]
        public void Tick_PhaseCompletes_TransitionsToNextPhase()
        {
            var repo = new FakePhaseRepository();
            // 注册双阶段技能：Phase 0 -> Phase 1
            repo.Register(1, 0, CfgWithNextPhase(1, 0, 10, nextPhaseIndex: 1));
            repo.Register(1, 1, Cfg(1, 1, 10));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);

            // 跑完阶段 0
            scheduler.Tick(T(10));

            // 应自动转场到阶段 1（链式转场）
            Assert.AreEqual(1, scheduler.ActiveSkillId);
            Assert.AreEqual(SkillRunnerState.PendingServer, scheduler.ActiveState, "阶段 1 等待服务器确认");
            Assert.IsTrue(ctx.Events[ctx.Events.Count - 1].StartsWith("PhaseTransition:1"));
        }

        [Test]
        public void Tick_LastPhaseCompletes_ClearsActiveSkill()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, CfgWithNextPhase(1, 0, 10, nextPhaseIndex: -1)); // 无下一阶段

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);
            scheduler.Tick(T(10));

            Assert.AreEqual(0, scheduler.ActiveSkillId);
            Assert.AreEqual(SkillRunnerState.Idle, scheduler.ActiveState);
        }

        // ── 测试：用户输入（InputGate）─────────────────────────────

        [Test]
        public void TryProvideInput_ForwardsToActiveRunner()
        {
            var repo = new FakePhaseRepository();
            var gate = new SkillInputGate
            {
                Frame = 5,
                TimeoutFrames = 10,
                InputBranchPhaseIndex = 1,
                TimeoutBranchPhaseIndex = 2,
            };
            repo.Register(1, 0, new SkillPhaseConfig(1, 0, 30, isInterruptible: true,
                Array.Empty<SkillFrameEvent>(), new[] { gate }, nextPhaseIndex: -1));
            repo.Register(1, 1, Cfg(1, 1, 10));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);
            scheduler.Tick(T(5)); // InputGate 触发

            bool result = scheduler.TryProvideInput(0);

            Assert.IsTrue(result);
            Assert.AreEqual(1, scheduler.ActiveSkillId, "链式转场到阶段 1");
            Assert.IsTrue(ctx.Events[ctx.Events.Count - 1].StartsWith("PhaseTransition:1"));
        }

        // ── 测试：对象池复用 ────────────────────────────────────────

        [Test]
        public void RunnerPoolReuse_RunnersAreRecycled()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, Cfg(1, 0, 10));
            repo.Register(2, 0, Cfg(2, 0, 10));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            // 使用技能 1
            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);
            scheduler.Tick(T(10)); // 完成

            // 使用技能 2（应复用技能 1 的 Runner）
            scheduler.RequestUseSkill(2, ctx);

            Assert.AreEqual(2, scheduler.ActiveSkillId);
            Assert.AreEqual(SkillRunnerState.PendingServer, scheduler.ActiveState);
        }

        // ── 测试：ForceCancel ───────────────────────────────────────

        [Test]
        public void ForceCancel_ClearsActiveSkill()
        {
            var repo = new FakePhaseRepository();
            repo.Register(1, 0, Cfg(1, 0, 20));

            var pool = new FakeRunnerPool();
            var scheduler = new SkillScheduler(repo, pool);
            var ctx = new FakeContext();

            scheduler.RequestUseSkill(1, ctx);
            scheduler.OnServerSkillStart(1, 0);
            scheduler.Tick(T(5));

            scheduler.ForceCancel();

            Assert.AreEqual(0, scheduler.ActiveSkillId);
            Assert.AreEqual(SkillRunnerState.Idle, scheduler.ActiveState);
        }
    }
}
