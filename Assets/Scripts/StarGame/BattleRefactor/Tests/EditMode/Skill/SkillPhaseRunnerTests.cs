using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace StarGame.BattleRefactor.Skill.Tests
{
    /// <summary>
    /// SkillPhaseRunner 单元测试（18 用例）
    /// 覆盖：生命周期 / 客户端预播放 / Client 帧事件 / Server 双轨道 /
    ///        InputGate / 攻速缩放 / 打断 / Reset
    /// </summary>
    public sealed class SkillPhaseRunnerTests
    {
        // ── 测试辅助 ─────────────────────────────────────────────────

        private sealed class FakeContext : ISkillExecutionContext
        {
            public ulong OwnerId => 1001;
            public ulong TargetId => 2001;
            public float SpeedMultiplier { get; set; } = 1.0f;

            public readonly List<(SkillFrameEvent evt, int frame)> ClientEffects = new List<(SkillFrameEvent, int)>();
            public readonly List<(SkillFrameEvent evt, int local, int server)> ServerConfirmed = new List<(SkillFrameEvent, int, int)>();
            public readonly List<(int gateIndex, int timeout)> GateReached = new List<(int, int)>();
            public readonly List<(int phaseIndex, PhaseTransitionReason reason)> Transitions = new List<(int, PhaseTransitionReason)>();
            public readonly List<(SkillRunnerState prev, SkillRunnerState next)> States = new List<(SkillRunnerState, SkillRunnerState)>();

            public void OnClientEffect(SkillFrameEvent evt, int localFrame)
                => ClientEffects.Add((evt, localFrame));
            public void OnServerEffectConfirmed(SkillFrameEvent evt, int local, int server)
                => ServerConfirmed.Add((evt, local, server));
            public void OnInputGateReached(int gateIndex, int timeoutFrames)
                => GateReached.Add((gateIndex, timeoutFrames));
            public void OnPhaseTransitionRequest(int targetPhaseIndex, PhaseTransitionReason reason)
                => Transitions.Add((targetPhaseIndex, reason));
            public void OnStateChanged(SkillRunnerState p, SkillRunnerState n)
                => States.Add((p, n));
        }

        /// <summary>把帧数转换为 deltaTime（基于 LogicFrameRate）</summary>
        private static float T(int frames) => frames / SkillPhaseRunner.LogicFrameRate;

        private static SkillPhaseConfig Cfg(int totalFrames, params SkillFrameEvent[] events)
            => new SkillPhaseConfig(101, 0, totalFrames, isInterruptible: true, events);

        private static SkillFrameEvent HitAt(int frame, float dmg = 1f)
            => new SkillFrameEvent
            {
                Frame = frame,
                Type = SkillEventType.TriggerHit,
                Track = SkillTrack.Client,
                FloatParam = dmg
            };

        private static SkillFrameEvent ServerHitAt(int frame, int effectId, float dmg = 1f)
            => new SkillFrameEvent
            {
                Frame = frame,
                Type = SkillEventType.TriggerHit,
                Track = SkillTrack.Server,
                EffectId = effectId,
                FloatParam = dmg
            };

        // ── 生命周期（4 用例）────────────────────────────────────────

        [Test]
        public void Init_MovesToPendingServer()
        {
            var r = new SkillPhaseRunner();
            r.Init(Cfg(10), new FakeContext());
            Assert.AreEqual(SkillRunnerState.PendingServer, r.State);
        }

        [Test]
        public void OnServerConfirm_MovesToRunning()
        {
            var r = new SkillPhaseRunner();
            r.Init(Cfg(10), new FakeContext());
            r.OnServerConfirm(0);
            Assert.AreEqual(SkillRunnerState.Running, r.State);
        }

        [Test]
        public void ClientEffect_FiresDuringPendingServer_BeforeServerConfirm()
        {
            // 客户端预播放：未收到服务器确认，Client-track 仍应立即触发
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20, HitAt(5)), ctx);
            // 没有 OnServerConfirm
            r.Tick(T(5));

            Assert.AreEqual(SkillRunnerState.PendingServer, r.State);
            Assert.AreEqual(1, ctx.ClientEffects.Count, "PendingServer 下 Client-track 应立即触发（预播放）");
        }

        [Test]
        public void Tick_InPendingServer_DoesNotCompleteWithoutServerConfirm()
        {
            // 时间轴即便跑完也不触发 Completed，等 OnServerConfirm
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(10), ctx); // totalFrames=10，无 OnServerConfirm

            r.Tick(T(15)); // 超过 TotalFrames，但仍是 PendingServer

            Assert.AreEqual(SkillRunnerState.PendingServer, r.State);
            Assert.AreEqual(0, ctx.Transitions.Count, "PendingServer 下不触发转场");
        }

        // ── Running 状态完成（1 用例）─────────────────────────────────

        [Test]
        public void Tick_InRunning_BeyondTotalFrames_MovesToCompleted()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(10), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(10));

            Assert.AreEqual(SkillRunnerState.Completed, r.State);
            Assert.AreEqual(1, ctx.Transitions.Count);
            Assert.AreEqual(PhaseTransitionReason.NaturalEnd, ctx.Transitions[0].reason);
            Assert.AreEqual(-1, ctx.Transitions[0].phaseIndex);
        }

        // ── Client-track 帧事件（3 用例）─────────────────────────────

        [Test]
        public void ClientEvent_FiresAtCorrectFrame()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20, HitAt(5)), ctx);
            r.OnServerConfirm(0);

            r.Tick(T(3)); Assert.AreEqual(0, ctx.ClientEffects.Count, "帧 3 < Frame=5");
            r.Tick(T(2)); Assert.AreEqual(1, ctx.ClientEffects.Count, "帧 5 触发");
        }

        [Test]
        public void ClientEvent_NotFiredTwice()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20, HitAt(3)), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(3));
            r.Tick(T(3));
            Assert.AreEqual(1, ctx.ClientEffects.Count, "同一事件不重复触发");
        }

        [Test]
        public void MultipleClientEvents_AllFire_InOneTickAdvance()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20,
                new SkillFrameEvent { Frame = 2, Type = SkillEventType.PlayAnim, Track = SkillTrack.Client },
                new SkillFrameEvent { Frame = 5, Type = SkillEventType.TriggerHit, Track = SkillTrack.Client },
                new SkillFrameEvent { Frame = 8, Type = SkillEventType.PlayVfx, Track = SkillTrack.Client }), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(10)); // 一次跳到帧 10

            Assert.AreEqual(3, ctx.ClientEffects.Count);
            Assert.AreEqual(SkillEventType.PlayAnim, ctx.ClientEffects[0].evt.Type);
            Assert.AreEqual(SkillEventType.TriggerHit, ctx.ClientEffects[1].evt.Type);
            Assert.AreEqual(SkillEventType.PlayVfx, ctx.ClientEffects[2].evt.Type);
        }

        // ── Server-track 双轨道（2 用例）─────────────────────────────

        [Test]
        public void ServerTrackEvent_NotFiredImmediately_PendingUntilCallback()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20, ServerHitAt(5, effectId: 101)), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(10)); // 到达 frame=5，Server-track 进入 pending

            Assert.AreEqual(0, ctx.ClientEffects.Count, "Server-track 不走 Client 回调");
            Assert.AreEqual(0, ctx.ServerConfirmed.Count, "尚未收到服务器回包，不触发");
        }

        [Test]
        public void OnServerEffect_TriggersConfirmedCallback()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20, ServerHitAt(5, effectId: 101, dmg: 2.5f)), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(10));

            r.OnServerEffect(effectId: 101, serverFrame: 200);

            Assert.AreEqual(1, ctx.ServerConfirmed.Count);
            Assert.AreEqual(2.5f, ctx.ServerConfirmed[0].evt.FloatParam);
            Assert.AreEqual(200, ctx.ServerConfirmed[0].server);
        }

        // ── 攻速缩放（2 用例）────────────────────────────────────────

        [Test]
        public void SpeedMultiplier_2x_HalvesRequiredDeltaTime()
        {
            // speedMultiplier=2 → T(4) 内 elapsedTime=4/30*2 → localFrame=8 < 10
            //                      T(1) 后 elapsedTime=5/30*2 → localFrame=10，触发
            var ctx = new FakeContext { SpeedMultiplier = 2.0f };
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20, HitAt(10)), ctx);
            r.OnServerConfirm(0);

            r.Tick(T(4)); Assert.AreEqual(0, ctx.ClientEffects.Count, "localFrame=8 < 10");
            r.Tick(T(1)); Assert.AreEqual(1, ctx.ClientEffects.Count, "localFrame=10 触发");
        }

        [Test]
        public void SpeedMultiplier_Half_DoublesDuration()
        {
            // speedMultiplier=0.5 → T(15) 后 elapsedTime=15/30*0.5 → localFrame=7 < 10
            //                        T(5)  后 elapsedTime=20/30*0.5 → localFrame=10，触发
            var ctx = new FakeContext { SpeedMultiplier = 0.5f };
            var r = new SkillPhaseRunner();
            r.Init(Cfg(30, HitAt(10)), ctx);
            r.OnServerConfirm(0);

            r.Tick(T(15)); Assert.AreEqual(0, ctx.ClientEffects.Count, "localFrame=7 < 10");
            r.Tick(T(5)); Assert.AreEqual(1, ctx.ClientEffects.Count, "localFrame=10 触发");
        }

        // ── InputGate 二次输入（3 用例）──────────────────────────────

        private static SkillPhaseConfig CfgWithGate(int totalFrames, int gateFrame,
            int timeout, int inputBranch = 1, int timeoutBranch = 2)
        {
            var gate = new SkillInputGate
            {
                Frame = gateFrame,
                TimeoutFrames = timeout,
                InputBranchPhaseIndex = inputBranch,
                TimeoutBranchPhaseIndex = timeoutBranch,
            };
            return new SkillPhaseConfig(101, 0, totalFrames, isInterruptible: true,
                Array.Empty<SkillFrameEvent>(), new[] { gate });
        }

        [Test]
        public void InputGate_Reached_SwitchesToWaitingInput()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(CfgWithGate(30, gateFrame: 5, timeout: 10), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(5));

            Assert.AreEqual(SkillRunnerState.WaitingInput, r.State);
            Assert.AreEqual(10, ctx.GateReached[0].timeout);
        }

        [Test]
        public void TryProvideInput_WhileWaiting_RequestsInputBranch()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(CfgWithGate(30, gateFrame: 5, timeout: 10, inputBranch: 1), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(5));

            bool result = r.TryProvideInput(0);

            Assert.IsTrue(result);
            Assert.AreEqual(SkillRunnerState.Completed, r.State);
            Assert.AreEqual(1, ctx.Transitions[0].phaseIndex);
            Assert.AreEqual(PhaseTransitionReason.UserInput, ctx.Transitions[0].reason);
        }

        [Test]
        public void InputGate_Timeout_RequestsTimeoutBranch()
        {
            // timeout=8帧；_waitElapsedTime 在 WaitingInput 期间独立累积
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(CfgWithGate(30, gateFrame: 5, timeout: 8, timeoutBranch: 2), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(5));  // → WaitingInput，_waitElapsedTime = 0

            r.Tick(T(7));  // waitElapsed = 7 < 8，仍等待
            Assert.AreEqual(SkillRunnerState.WaitingInput, r.State);

            r.Tick(T(1));  // waitElapsed = 8 = timeout，超时
            Assert.AreEqual(SkillRunnerState.Completed, r.State);
            Assert.AreEqual(2, ctx.Transitions[0].phaseIndex);
            Assert.AreEqual(PhaseTransitionReason.InputTimeout, ctx.Transitions[0].reason);
        }

        // ── 打断（2 用例）────────────────────────────────────────────

        [Test]
        public void TryInterrupt_WhileRunning_Succeeds()
        {
            var r = new SkillPhaseRunner();
            r.Init(Cfg(20), new FakeContext());
            r.OnServerConfirm(0);

            Assert.IsTrue(r.TryInterrupt());
            Assert.AreEqual(SkillRunnerState.Interrupted, r.State);
        }

        [Test]
        public void TryInterrupt_NonInterruptible_ReturnsFalse()
        {
            var r = new SkillPhaseRunner();
            r.Init(new SkillPhaseConfig(101, 0, 20, isInterruptible: false,
                Array.Empty<SkillFrameEvent>()), new FakeContext());
            r.OnServerConfirm(0);

            Assert.IsFalse(r.TryInterrupt());
            Assert.AreEqual(SkillRunnerState.Running, r.State);
        }

        // ── Reset / 对象池复用（1 用例）──────────────────────────────

        [Test]
        public void Reset_MovesToIdle_AndCanReinit()
        {
            var ctx = new FakeContext();
            var r = new SkillPhaseRunner();
            r.Init(Cfg(10), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(10)); // → Completed

            r.Reset();
            Assert.AreEqual(SkillRunnerState.Idle, r.State);

            r.Init(Cfg(20), ctx);
            r.OnServerConfirm(0);
            r.Tick(T(5)); // Running（5 < 20）
            Assert.AreEqual(SkillRunnerState.Running, r.State);
        }
    }
}

public sealed class SkillPhaseRunnerTests
{
    // ── 测试辅助 ─────────────────────────────────────────────────

    private sealed class FakeContext : ISkillExecutionContext
    {
        public ulong OwnerId => 1001;
        public ulong TargetId => 2001;
        public float SpeedMultiplier { get; set; } = 1.0f;

        public readonly List<(SkillFrameEvent evt, int frame)> ClientEffects = new List<(SkillFrameEvent, int)>();
        public readonly List<(SkillFrameEvent evt, int local, int server)> ServerConfirmed = new List<(SkillFrameEvent, int, int)>();
        public readonly List<(int gateIndex, int timeout)> GateReached = new List<(int, int)>();
        public readonly List<(int phaseIndex, PhaseTransitionReason reason)> Transitions = new List<(int, PhaseTransitionReason)>();
        public readonly List<(SkillRunnerState prev, SkillRunnerState next)> States = new List<(SkillRunnerState, SkillRunnerState)>();

        public void OnClientEffect(SkillFrameEvent evt, int localFrame)
            => ClientEffects.Add((evt, localFrame));
        public void OnServerEffectConfirmed(SkillFrameEvent evt, int local, int server)
            => ServerConfirmed.Add((evt, local, server));
        public void OnInputGateReached(int gateIndex, int timeoutFrames)
            => GateReached.Add((gateIndex, timeoutFrames));
        public void OnPhaseTransitionRequest(int targetPhaseIndex, PhaseTransitionReason reason)
            => Transitions.Add((targetPhaseIndex, reason));
        public void OnStateChanged(SkillRunnerState p, SkillRunnerState n)
            => States.Add((p, n));
    }

    // 默认配置：只有 Client-track 事件，无 InputGate
    private static SkillPhaseConfig Cfg(int totalFrames, params SkillFrameEvent[] events)
        => new SkillPhaseConfig(101, 0, totalFrames, isInterruptible: true, events);

    private static SkillFrameEvent HitAt(int frame, float dmg = 1f)
        => new SkillFrameEvent
        {
            Frame = frame,
            Type = SkillEventType.TriggerHit,
            Track = SkillTrack.Client,
            FloatParam = dmg
        };

    private static SkillFrameEvent ServerHitAt(int frame, int effectId, float dmg = 1f)
        => new SkillFrameEvent
        {
            Frame = frame,
            Type = SkillEventType.TriggerHit,
            Track = SkillTrack.Server,
            EffectId = effectId,
            FloatParam = dmg
        };

    // ── 生命周期（4 用例）────────────────────────────────────────

    [Test]
    public void Init_MovesToPendingServer()
    {
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10), new FakeContext());
        Assert.AreEqual(SkillRunnerState.PendingServer, r.State);
    }

    [Test]
    public void OnServerConfirm_MovesToRunning()
    {
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10), new FakeContext());
        r.OnServerConfirm(0);
        Assert.AreEqual(SkillRunnerState.Running, r.State);
    }

    [Test]
    public void Tick_DoesNothing_WhenPendingServer()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10, HitAt(2)), ctx);

        r.Tick(5);

        Assert.AreEqual(SkillRunnerState.PendingServer, r.State);
        Assert.AreEqual(0, ctx.ClientEffects.Count);
    }

    [Test]
    public void Tick_BeyondTotalFrames_MovesToCompleted_AndRequestsTransition()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10), ctx);
        r.OnServerConfirm(0);
        r.Tick(10);

        Assert.AreEqual(SkillRunnerState.Completed, r.State);
        Assert.AreEqual(1, ctx.Transitions.Count);
        Assert.AreEqual(PhaseTransitionReason.NaturalEnd, ctx.Transitions[0].reason);
        Assert.AreEqual(-1, ctx.Transitions[0].phaseIndex); // NextPhaseIndex 默认 -1
    }

    // ── Client-track 帧事件（4 用例）─────────────────────────────

    [Test]
    public void ClientEvent_FiresAtCorrectFrame()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(5)), ctx);
        r.OnServerConfirm(0);

        r.Tick(3); Assert.AreEqual(0, ctx.ClientEffects.Count, "帧 3 < Frame=5");
        r.Tick(5); Assert.AreEqual(1, ctx.ClientEffects.Count, "帧 5 触发");
    }

    [Test]
    public void ClientEvent_NotFiredTwice()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(3)), ctx);
        r.OnServerConfirm(0);
        r.Tick(3);
        r.Tick(6);
        Assert.AreEqual(1, ctx.ClientEffects.Count);
    }

    [Test]
    public void MultipleClientEvents_AllFire_InOneTickAdvance()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20,
            new SkillFrameEvent { Frame = 2, Type = SkillEventType.PlayAnim, Track = SkillTrack.Client },
            new SkillFrameEvent { Frame = 5, Type = SkillEventType.TriggerHit, Track = SkillTrack.Client },
            new SkillFrameEvent { Frame = 8, Type = SkillEventType.PlayVfx, Track = SkillTrack.Client }), ctx);
        r.OnServerConfirm(0);
        r.Tick(10);

        Assert.AreEqual(3, ctx.ClientEffects.Count);
        Assert.AreEqual(SkillEventType.PlayAnim, ctx.ClientEffects[0].evt.Type);
        Assert.AreEqual(SkillEventType.TriggerHit, ctx.ClientEffects[1].evt.Type);
        Assert.AreEqual(SkillEventType.PlayVfx, ctx.ClientEffects[2].evt.Type);
    }

    [Test]
    public void ServerStartFrameOffset_IsRespected()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(5)), ctx);
        r.OnServerConfirm(serverStartFrame: 100);

        r.Tick(104); Assert.AreEqual(0, ctx.ClientEffects.Count, "本地帧 4 < 5");
        r.Tick(105); Assert.AreEqual(1, ctx.ClientEffects.Count, "本地帧 5 触发");
    }

    // ── Server-track 双轨道（2 用例）─────────────────────────────

    [Test]
    public void ServerTrackEvent_NotFiredImmediately_StaysInPending()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, ServerHitAt(5, effectId: 101)), ctx);
        r.OnServerConfirm(0);

        r.Tick(10); // 到达 frame=5，Server-track 事件进入 pending

        Assert.AreEqual(0, ctx.ClientEffects.Count, "Server-track 不走 Client 回调");
        Assert.AreEqual(0, ctx.ServerConfirmed.Count, "未收到服务器回包，不触发");
    }

    [Test]
    public void OnServerEffect_TriggersConfirmedCallback()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, ServerHitAt(5, effectId: 101, dmg: 2.5f)), ctx);
        r.OnServerConfirm(0);
        r.Tick(10); // 注册 pending

        r.OnServerEffect(effectId: 101, serverFrame: 200); // 服务器回包

        Assert.AreEqual(1, ctx.ServerConfirmed.Count);
        Assert.AreEqual(101, ctx.ServerConfirmed[0].evt.EffectId);
        Assert.AreEqual(2.5f, ctx.ServerConfirmed[0].evt.FloatParam);
        Assert.AreEqual(200, ctx.ServerConfirmed[0].server);
    }

    // ── 攻速缩放（2 用例）────────────────────────────────────────

    [Test]
    public void SpeedMultiplier_2x_HalvesRequiredGlobalFrames()
    {
        var ctx = new FakeContext { SpeedMultiplier = 2.0f };
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(10)), ctx);
        r.OnServerConfirm(0);

        r.Tick(4); Assert.AreEqual(0, ctx.ClientEffects.Count, "effectiveLocal=8 < 10");
        r.Tick(5); Assert.AreEqual(1, ctx.ClientEffects.Count, "effectiveLocal=10 触发");
    }

    [Test]
    public void SpeedMultiplier_Half_DoublesDuration()
    {
        var ctx = new FakeContext { SpeedMultiplier = 0.5f };
        var r = new SkillPhaseRunner();
        r.Init(Cfg(30, HitAt(10)), ctx);
        r.OnServerConfirm(0);

        r.Tick(15); Assert.AreEqual(0, ctx.ClientEffects.Count, "effectiveLocal=7 < 10");
        r.Tick(20); Assert.AreEqual(1, ctx.ClientEffects.Count, "effectiveLocal=10 触发");
    }

    // ── InputGate 二次输入（3 用例）──────────────────────────────

    private static SkillPhaseConfig CfgWithGate(int totalFrames, int gateFrame,
        int timeout, int inputBranch = 1, int timeoutBranch = 2)
    {
        var gate = new SkillInputGate
        {
            Frame = gateFrame,
            TimeoutFrames = timeout,
            InputBranchPhaseIndex = inputBranch,
            TimeoutBranchPhaseIndex = timeoutBranch,
        };
        return new SkillPhaseConfig(101, 0, totalFrames, isInterruptible: true,
            events: Array.Empty<SkillFrameEvent>(),
            inputGates: new[] { gate });
    }

    [Test]
    public void InputGate_Reached_SwitchesToWaitingInput()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(CfgWithGate(30, gateFrame: 5, timeout: 10), ctx);
        r.OnServerConfirm(0);
        r.Tick(5);

        Assert.AreEqual(SkillRunnerState.WaitingInput, r.State);
        Assert.AreEqual(1, ctx.GateReached.Count);
        Assert.AreEqual(10, ctx.GateReached[0].timeout);
    }

    [Test]
    public void TryProvideInput_WhileWaiting_RequestsInputBranch()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(CfgWithGate(30, 5, timeout: 10, inputBranch: 1), ctx);
        r.OnServerConfirm(0);
        r.Tick(5); // → WaitingInput

        bool result = r.TryProvideInput(inputData: 0);

        Assert.IsTrue(result);
        Assert.AreEqual(SkillRunnerState.Completed, r.State);
        Assert.AreEqual(1, ctx.Transitions.Count);
        Assert.AreEqual(1, ctx.Transitions[0].phaseIndex);
        Assert.AreEqual(PhaseTransitionReason.UserInput, ctx.Transitions[0].reason);
    }

    [Test]
    public void InputGate_Timeout_RequestsTimeoutBranch()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        // timeout = 8 基准帧
        r.Init(CfgWithGate(30, gateFrame: 5, timeout: 8, timeoutBranch: 2), ctx);
        r.OnServerConfirm(serverStartFrame: 0);
        r.Tick(5); // → WaitingInput，_waitStartAbsoluteFrame = 5

        r.Tick(12); // elapsed = (12-5)*1.0 = 7 < 8，未超时
        Assert.AreEqual(SkillRunnerState.WaitingInput, r.State);

        r.Tick(13); // elapsed = (13-5)*1.0 = 8 = timeout，超时
        Assert.AreEqual(SkillRunnerState.Completed, r.State);
        Assert.AreEqual(2, ctx.Transitions[0].phaseIndex);
        Assert.AreEqual(PhaseTransitionReason.InputTimeout, ctx.Transitions[0].reason);
    }

    // ── 打断（2 用例）────────────────────────────────────────────

    [Test]
    public void TryInterrupt_WhileRunning_Succeeds()
    {
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20), new FakeContext());
        r.OnServerConfirm(0);

        Assert.IsTrue(r.TryInterrupt());
        Assert.AreEqual(SkillRunnerState.Interrupted, r.State);
    }

    [Test]
    public void TryInterrupt_NonInterruptible_ReturnsFalse()
    {
        var r = new SkillPhaseRunner();
        r.Init(new SkillPhaseConfig(101, 0, 20, isInterruptible: false,
            Array.Empty<SkillFrameEvent>()), new FakeContext());
        r.OnServerConfirm(0);

        Assert.IsFalse(r.TryInterrupt());
        Assert.AreEqual(SkillRunnerState.Running, r.State);
    }

    // ── Reset / 对象池复用（1 用例）──────────────────────────────

    [Test]
    public void Reset_MovesToIdle_AndCanReinit()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10), ctx);
        r.OnServerConfirm(0);
        r.Tick(10); // → Completed

        r.Reset();
        Assert.AreEqual(SkillRunnerState.Idle, r.State);

        r.Init(Cfg(20), ctx);
        r.OnServerConfirm(50);
        r.Tick(55); // localFrame = 5, totalFrames = 20 → Running
        Assert.AreEqual(SkillRunnerState.Running, r.State);
    }
}
}

public sealed class SkillPhaseRunnerTests
{
    // ── 测试辅助 ─────────────────────────────────────────────────

    /// <summary>最简 Fake Context，记录所有回调供断言</summary>
    private sealed class FakeContext : ISkillExecutionContext
    {
        public ulong OwnerId => 1001;
        public ulong TargetId => 2001;
        public float SpeedMultiplier { get; set; } = 1.0f;

        public readonly List<(SkillFrameEvent evt, int frame)> Fired = new List<(SkillFrameEvent, int)>();
        public readonly List<(SkillRunnerState prev, SkillRunnerState next)> States = new List<(SkillRunnerState, SkillRunnerState)>();

        public void OnFrameEvent(SkillFrameEvent evt, int localFrame) => Fired.Add((evt, localFrame));
        public void OnStateChanged(SkillRunnerState p, SkillRunnerState n) => States.Add((p, n));
    }

    private static SkillPhaseConfig Cfg(int totalFrames, params SkillFrameEvent[] events)
        => new SkillPhaseConfig(skillId: 101, phaseIndex: 0,
            totalFrames: totalFrames, isInterruptible: true, events: events);

    private static SkillFrameEvent HitAt(int frame, float dmg = 1f)
        => new SkillFrameEvent { Frame = frame, Type = SkillEventType.TriggerHit, FloatParam = dmg };

    // ── 生命周期 ──────────────────────────────────────────────────

    [Test]
    public void Init_MovesToPendingServer()
    {
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10), new FakeContext());
        Assert.AreEqual(SkillRunnerState.PendingServer, r.State);
    }

    [Test]
    public void OnServerConfirm_MovesToRunning()
    {
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10), new FakeContext());
        r.OnServerConfirm(serverStartFrame: 0);
        Assert.AreEqual(SkillRunnerState.Running, r.State);
    }

    [Test]
    public void Tick_DoesNothing_WhenPendingServer()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10, HitAt(2)), ctx);

        r.Tick(absoluteFrame: 5); // 未 OnServerConfirm，应无效果

        Assert.AreEqual(SkillRunnerState.PendingServer, r.State);
        Assert.AreEqual(0, ctx.Fired.Count);
    }

    [Test]
    public void Tick_BeyondTotalFrames_MovesToCompleted()
    {
        var r = new SkillPhaseRunner();
        r.Init(Cfg(totalFrames: 10), new FakeContext());
        r.OnServerConfirm(0);
        r.Tick(10);
        Assert.AreEqual(SkillRunnerState.Completed, r.State);
    }

    // ── 帧事件触发 ────────────────────────────────────────────────

    [Test]
    public void Event_FiresAtCorrectFrame()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(frame: 5)), ctx);
        r.OnServerConfirm(0);

        r.Tick(3);
        Assert.AreEqual(0, ctx.Fired.Count, "帧 3 不应触发 Frame=5 的事件");

        r.Tick(5);
        Assert.AreEqual(1, ctx.Fired.Count, "帧 5 应触发事件");
        Assert.AreEqual(SkillEventType.TriggerHit, ctx.Fired[0].evt.Type);
    }

    [Test]
    public void Event_NotFiredTwice()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(3)), ctx);
        r.OnServerConfirm(0);
        r.Tick(3);
        r.Tick(6);
        Assert.AreEqual(1, ctx.Fired.Count, "同一事件不应重复触发");
    }

    [Test]
    public void MultipleEvents_AllFire_WithSingleLargeTickAdvance()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20,
            new SkillFrameEvent { Frame = 2, Type = SkillEventType.PlayAnim },
            new SkillFrameEvent { Frame = 5, Type = SkillEventType.TriggerHit },
            new SkillFrameEvent { Frame = 8, Type = SkillEventType.PlayVfx }), ctx);
        r.OnServerConfirm(0);

        r.Tick(10); // 一次跳到帧 10，三个事件全应触发

        Assert.AreEqual(3, ctx.Fired.Count);
        Assert.AreEqual(SkillEventType.PlayAnim, ctx.Fired[0].evt.Type);
        Assert.AreEqual(SkillEventType.TriggerHit, ctx.Fired[1].evt.Type);
        Assert.AreEqual(SkillEventType.PlayVfx, ctx.Fired[2].evt.Type);
    }

    [Test]
    public void ServerStartFrameOffset_IsRespected()
    {
        // 服务器从全局帧 100 开始 → 全局帧 104 = 本地帧 4 < 5，不触发
        //                          → 全局帧 105 = 本地帧 5，触发
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(frame: 5)), ctx);
        r.OnServerConfirm(serverStartFrame: 100);

        r.Tick(104); Assert.AreEqual(0, ctx.Fired.Count, "本地帧 4 < 5");
        r.Tick(105); Assert.AreEqual(1, ctx.Fired.Count, "本地帧 5 触发");
    }

    // ── 攻速缩放 ──────────────────────────────────────────────────

    [Test]
    public void SpeedMultiplier_2x_HalvesRequiredGlobalFrames()
    {
        // speedMultiplier=2 → 全局帧 5 时 effectiveLocal = 5×2=10，触发 Frame=10 事件
        var ctx = new FakeContext { SpeedMultiplier = 2.0f };
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20, HitAt(frame: 10)), ctx);
        r.OnServerConfirm(0);

        r.Tick(4); Assert.AreEqual(0, ctx.Fired.Count, "effectiveLocal=8 < 10");
        r.Tick(5); Assert.AreEqual(1, ctx.Fired.Count, "effectiveLocal=10 触发");
    }

    [Test]
    public void SpeedMultiplier_Half_DoublesDuration()
    {
        // speedMultiplier=0.5 → 需要全局帧 20 才到 effectiveLocal=10
        var ctx = new FakeContext { SpeedMultiplier = 0.5f };
        var r = new SkillPhaseRunner();
        r.Init(Cfg(30, HitAt(frame: 10)), ctx);
        r.OnServerConfirm(0);

        r.Tick(15); Assert.AreEqual(0, ctx.Fired.Count, "effectiveLocal=(int)(7.5)=7 < 10");
        r.Tick(20); Assert.AreEqual(1, ctx.Fired.Count, "effectiveLocal=10 触发");
    }

    // ── 打断 ──────────────────────────────────────────────────────

    [Test]
    public void TryInterrupt_WhileRunning_Succeeds()
    {
        var r = new SkillPhaseRunner();
        r.Init(Cfg(20), new FakeContext());
        r.OnServerConfirm(0);

        Assert.IsTrue(r.TryInterrupt());
        Assert.AreEqual(SkillRunnerState.Interrupted, r.State);
    }

    [Test]
    public void TryInterrupt_NonInterruptible_ReturnsFalse()
    {
        var r = new SkillPhaseRunner();
        r.Init(new SkillPhaseConfig(101, 0, 20, isInterruptible: false,
            Array.Empty<SkillFrameEvent>()), new FakeContext());
        r.OnServerConfirm(0);

        Assert.IsFalse(r.TryInterrupt());
        Assert.AreEqual(SkillRunnerState.Running, r.State);
    }

    // ── Reset / 对象池复用 ────────────────────────────────────────

    [Test]
    public void Reset_MovesToIdle_AndCanReinit()
    {
        var ctx = new FakeContext();
        var r = new SkillPhaseRunner();
        r.Init(Cfg(10), ctx);
        r.OnServerConfirm(0);
        r.Tick(10); // → Completed

        r.Reset();
        Assert.AreEqual(SkillRunnerState.Idle, r.State);

        // 重新初始化后应能正常运行
        r.Init(Cfg(20), ctx);
        r.OnServerConfirm(serverStartFrame: 50);
        r.Tick(55); // localFrame = 55-50 = 5, totalFrames = 20 → Running
        Assert.AreEqual(SkillRunnerState.Running, r.State);
    }
}
}
