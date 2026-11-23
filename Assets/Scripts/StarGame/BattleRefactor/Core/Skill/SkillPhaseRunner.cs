using System;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 技能阶段执行器 — <see cref="ISkillRunner"/> 的标准实现。
    /// <para>替代目标：SkillStage(73KB) + StageHandle(38KB) 的帧驱动职责。</para>
    ///
    /// <para><b>双轨道执行模型：</b></para>
    /// <list type="bullet">
    ///   <item><b>Client-track</b>：Runner 到帧立刻调用
    ///     <see cref="ISkillExecutionContext.OnClientEffect"/>（动作/特效/音效）。</item>
    ///   <item><b>Server-track</b>：Runner 到帧时存入内部 pending 列表；
    ///     收到服务器回包 <see cref="OnServerEffect"/> 后触发
    ///     <see cref="ISkillExecutionContext.OnServerEffectConfirmed"/>（伤害/位移/受击）。</item>
    /// </list>
    ///
    /// <para><b>InputGate（二次输入）：</b></para>
    /// <para>到达 <see cref="SkillInputGate.Frame"/> 时冻结时间轴，进入
    /// <see cref="SkillRunnerState.WaitingInput"/>；
    /// 玩家调用 <see cref="TryProvideInput"/> 或超时后请求转场，当前 Runner 结束。</para>
    ///
    /// <para>对象池友好：<see cref="Init"/> / <see cref="Reset"/> 配对使用，内部无 GC 分配。</para>
    /// </summary>
    public sealed class SkillPhaseRunner : ISkillRunner
    {
        // ── 内部数据结构（预分配，对象池无 GC）───────────────────────
        private struct PendingServerEffect
        {
            public int EffectId;
            public SkillFrameEvent Event;
            public int LocalFrame;
        }

        private const int MaxPendingEffects = 16;
        private readonly PendingServerEffect[] _pendingEffects = new PendingServerEffect[MaxPendingEffects];

        /// <summary>
        /// 技能时间轴的逻辑帧率（帧/秒）。
        /// <see cref="SkillPhaseConfig"/> 中 Events 的 Frame 字段基于此帧率。
        /// </summary>
        public const float LogicFrameRate = 30f;

        // ── 运行时状态字段 ──────────────────────────────────────────────
        private SkillPhaseConfig _config;
        private ISkillExecutionContext _context;
        private int _serverStartFrame;       // 服务器锚点（保留供将来漂移校正）
        private int _nextEventIndex;
        private int _pendingEffectCount;
        private int _nextGateIndex;
        private int _activeGateIndex;
        private float _elapsedTime;          // 技能开始后已流逝的有效时间（秒，含 speedMultiplier）
        private float _waitElapsedTime;      // InputGate 内已等待的有效时间（秒）
        private SkillRunnerState _state;

        // ── ISkillRunner：属性 ──────────────────────────────────────

        public SkillRunnerState State => _state;
        public SkillPhaseConfig Config => _config;
        public bool IsWaitingForInput => _state == SkillRunnerState.WaitingInput;

        // ── ISkillRunner：生命周期 ──────────────────────────────────

        /// <inheritdoc/>
        public void Init(SkillPhaseConfig config, ISkillExecutionContext context)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (context == null) throw new ArgumentNullException(nameof(context));

            _config = config;
            _context = context;
            _serverStartFrame = -1;
            _nextEventIndex = 0;
            _pendingEffectCount = 0;
            _nextGateIndex = 0;
            _activeGateIndex = -1;
            _elapsedTime = 0f;
            _waitElapsedTime = 0f;
            SetState(SkillRunnerState.PendingServer);
        }

        /// <inheritdoc/>
        public void OnServerConfirm(int serverStartFrame)
        {
            if (_state != SkillRunnerState.PendingServer) return;
            _serverStartFrame = serverStartFrame;
            SetState(SkillRunnerState.Running);
        }

        /// <inheritdoc/>
        public void Tick(float deltaTime)
        {
            if (_state == SkillRunnerState.WaitingInput)
            {
                TickInputGate(deltaTime);
                return;
            }

            bool isActive = _state == SkillRunnerState.PendingServer
                         || _state == SkillRunnerState.Running;
            if (!isActive) return;

            float speed = _context.SpeedMultiplier > 0f ? _context.SpeedMultiplier : 1f;
            _elapsedTime += deltaTime * speed;
            int localFrame = (int)(_elapsedTime * LogicFrameRate);

            // ── 1. 执行到达当前有效帧的所有事件 ─────────────────────
            while (_nextEventIndex < _config.Events.Length)
            {
                var evt = _config.Events[_nextEventIndex];
                if (evt.Frame > localFrame) break;

                if (evt.Track == SkillTrack.Client)
                {
                    _context.OnClientEffect(evt, localFrame);
                }
                else
                {
                    // Server-track：存入 pending 列表，等服务器回包
                    RegisterPending(evt, localFrame);
                }
                _nextEventIndex++;
            }

            // ── 2. 检查 InputGate（按升序处理下一个未触发的门槛）────
            if (_nextGateIndex < _config.InputGates.Length)
            {
                ref readonly var gate = ref _config.InputGates[_nextGateIndex];
                if (gate.Frame <= localFrame)
                {
                    _activeGateIndex = _nextGateIndex++;
                    _waitElapsedTime = 0f;
                    SetState(SkillRunnerState.WaitingInput);
                    _context.OnInputGateReached(_activeGateIndex,
                        _config.InputGates[_activeGateIndex].TimeoutFrames);
                    return; // 冻结时间轴，下一帧由 TickInputGate 处理
                }
            }

            // ── 3. 检查阶段自然结束 ──────────────────────────────────
            //    条件：Client 事件全部消费 + 所有 Gate 已处理 + 超过总帧数
            //    注意：Server-track pending 不阻塞阶段结束
            if (_state == SkillRunnerState.Running
                && _nextEventIndex >= _config.Events.Length
                && _nextGateIndex >= _config.InputGates.Length
                && localFrame >= _config.TotalFrames)
            {
                SetState(SkillRunnerState.Completed);
                _context.OnPhaseTransitionRequest(_config.NextPhaseIndex, PhaseTransitionReason.NaturalEnd);
            }
        }

        /// <inheritdoc/>
        public void Reset()
        {
            _config = null;
            _context = null;
            _serverStartFrame = -1;
            _nextEventIndex = 0;
            _pendingEffectCount = 0;
            _nextGateIndex = 0;
            _activeGateIndex = -1;
            _elapsedTime = 0f;
            _waitElapsedTime = 0f;
            _state = SkillRunnerState.Idle; // 直接赋值，不触发回调
        }

        // ── ISkillRunner：服务器权威效果 ────────────────────────────

        /// <inheritdoc/>
        public void OnServerEffect(int effectId, int serverFrame)
        {
            for (int i = 0; i < _pendingEffectCount; i++)
            {
                if (_pendingEffects[i].EffectId != effectId) continue;

                var pending = _pendingEffects[i];
                _context.OnServerEffectConfirmed(pending.Event, pending.LocalFrame, serverFrame);

                // 移除：用最后一个覆盖当前槽（无序移除，O(1)）
                _pendingEffects[i] = _pendingEffects[--_pendingEffectCount];
                return;
            }
            // effectId 未找到：服务器发来了本阶段不认识的效果，静默忽略
        }

        // ── ISkillRunner：玩家输入 ──────────────────────────────────

        /// <inheritdoc/>
        public bool TryProvideInput(int inputData)
        {
            if (_state != SkillRunnerState.WaitingInput) return false;

            ref readonly var gate = ref _config.InputGates[_activeGateIndex];
            SetState(SkillRunnerState.Completed);
            _context.OnPhaseTransitionRequest(gate.InputBranchPhaseIndex, PhaseTransitionReason.UserInput);
            return true;
        }

        // ── ISkillRunner：打断 ──────────────────────────────────────

        /// <inheritdoc/>
        public bool TryInterrupt()
        {
            if (_state != SkillRunnerState.Running
                && _state != SkillRunnerState.PendingServer
                && _state != SkillRunnerState.WaitingInput)
                return false;

            if (!_config.IsInterruptible) return false;

            SetState(SkillRunnerState.Interrupted);
            return true;
        }

        // ── 内部工具 ────────────────────────────────────────────────

        /// <summary>
        /// WaitingInput 状态下的超时倒计时逻辑。
        /// 计时受 SpeedMultiplier 影响：攻速越高，等待窗口越短。
        /// </summary>
        private void TickInputGate(float deltaTime)
        {
            ref readonly var gate = ref _config.InputGates[_activeGateIndex];
            float speed = _context.SpeedMultiplier > 0f ? _context.SpeedMultiplier : 1f;
            _waitElapsedTime += deltaTime * speed;
            int elapsedFrames = (int)(_waitElapsedTime * LogicFrameRate);

            if (elapsedFrames >= gate.TimeoutFrames)
            {
                SetState(SkillRunnerState.Completed);
                _context.OnPhaseTransitionRequest(gate.TimeoutBranchPhaseIndex, PhaseTransitionReason.InputTimeout);
            }
        }

        /// <summary>将 Server-track 事件存入 pending 列表（预分配数组，无 GC）。</summary>
        private void RegisterPending(SkillFrameEvent evt, int localFrame)
        {
            if (_pendingEffectCount >= MaxPendingEffects)
            {
                // 超出上限（正常设计不应发生）：覆盖最旧的槽以防数组越界
                _pendingEffectCount = MaxPendingEffects - 1;
            }
            _pendingEffects[_pendingEffectCount++] = new PendingServerEffect
            {
                EffectId = evt.EffectId,
                Event = evt,
                LocalFrame = localFrame,
            };
        }

        private void SetState(SkillRunnerState next)
        {
            if (_state == next) return;
            var prev = _state;
            _state = next;
            _context?.OnStateChanged(prev, next);
        }
    }
}
