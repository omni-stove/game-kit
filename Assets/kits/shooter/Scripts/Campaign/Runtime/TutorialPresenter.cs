using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    // PlayerActionReader (100) が LateUpdate でそのフレームの状態を組み立ててから読む
    [DefaultExecutionOrder(110)]
    public sealed class TutorialPresenter : MonoBehaviour
    {
        public const string LogTag = "[Tutorial]";

        private static readonly string[] _deviceActionPaths =
        {
            InputActionPaths.Move,
            InputActionPaths.Look,
            InputActionPaths.Attack,
            InputActionPaths.Aim,
            InputActionPaths.Reload,
            InputActionPaths.Crouch,
            InputActionPaths.Cover,
            InputActionPaths.Jump,
            InputActionPaths.Sprint,
        };

        // 毎フレーム作り直さず使い回すのは、TutorialObservation が中身を写し取るので、渡した後に詰め直しても観測が変わらないため。
        private readonly List<string> _actions = new List<string>(4);
        private TutorialStepsSpec _spec;
        private TutorialSteps _steps;
        private TutorialProgressStore _store = new TutorialProgressStore();
        private PlayerActionReader _reader;
        private WeaponController _weapon;
        // シーンに置いたまま再コンパイルすると、Unity が private の値も保存し直し、null の InputAction を空のアクションとして戻してしまう (再生でシーンを読み直さないので、そのまま使われる)。
        [NonSerialized]
        private InputAction[] _deviceActions = Array.Empty<InputAction>();
        private InputDeviceKind _device = InputDeviceKind.KeyboardMouse;
        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private int _pendingHits;
        private bool _reloadStarted;
        private bool _running;
        private bool _subscribed;
        private float _completedSeconds;
        private TutorialStatus? _status;
        private GameBootstrap _waitingBootstrap;

        // Awake で読まず初めて引いたときに読むのは、Begin の前に差し替えた Spec を、入口 (GameContent) や Resources の読み込みより優先するため。
        public TutorialStepsSpec Spec
        {
            get => _spec ?? (_spec = LoadSpec());
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value));
                }

                if (_running)
                {
                    throw new InvalidOperationException("the tutorial is running; set the spec before Begin");
                }

                _spec = value;
                _steps = new TutorialSteps(value);
            }
        }

        public TutorialSteps Steps => _steps ?? (_steps = new TutorialSteps(Spec));

        public float CompletedDisplaySeconds => Spec.CompletedDisplaySeconds;

        public bool IsRunning => _running;

        public InputDeviceKind Device => _device;

        // 差し替えられるのは、テストで本物の記録を壊さないよう別のキーの store を使うため。
        public TutorialProgressStore Store
        {
            get => _store;
            set => _store = value ?? throw new ArgumentNullException(nameof(value));
        }

        public TutorialStatus? Status => _status;

        private void Start()
        {
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                enabled = false;
                return;
            }

            var menu = GameUi.Menu;
            if (menu == null)
            {
                Debug.LogWarning(LogTag + " no menu navigator is registered with GameUi.Menu; treating the tutorial as not requested", this);
            }

            var requested = menu != null && menu.TakeTutorialRequest();
            if (!TutorialSteps.ShouldStart(_store.IsCompleted, requested))
            {
                Debug.Log(LogTag + " already completed; open it from the main menu to see it again", this);
                enabled = false;
                return;
            }

            var bootstrap = GetComponent<GameBootstrap>();
            if (bootstrap == null)
            {
                Debug.LogError(LogTag + " needs a GameBootstrap on the same GameObject; rerun Shooter.Editor.BootstrapSceneBuilder.Build", this);
                enabled = false;
                return;
            }

            if (bootstrap.World != null)
            {
                BeginWith(bootstrap.World);
                return;
            }

            // GameBootstrap は Awake で作り終えるので、ここに来るのは作るのに失敗したか止められているとき
            if (!bootstrap.enabled)
            {
                Debug.LogError(LogTag + " the range was not built, so the tutorial cannot start", this);
                enabled = false;
                return;
            }

            _waitingBootstrap = bootstrap;
            bootstrap.Built += OnBuilt;
        }

        private void OnDestroy()
        {
            StopWaiting();
            Unsubscribe();
            ClearStatus();
        }

        private void OnEnable()
        {
            if (_running)
            {
                Subscribe();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void LateUpdate()
        {
            if (!_running)
            {
                return;
            }

            if (_reader == null || !_reader.IsBound)
            {
                Debug.LogError(LogTag + " the player was destroyed; stopping the tutorial", this);
                Stop();
                return;
            }

            _device = InputKeyLabels.DetectDevice(_deviceActions, _device);
            Tick(Time.deltaTime, _reader.Current, _reader.transform.position, _device);
        }

        private void OnBuilt(BootstrapWorld world)
        {
            StopWaiting();
            BeginWith(world);
        }

        private void BeginWith(BootstrapWorld world)
        {
            if (world.ActionReader == null)
            {
                Debug.LogError(LogTag + " the range has no player action reader; the tutorial cannot start", this);
                enabled = false;
                return;
            }

            _deviceActions = ResolveDeviceActions();
            _device = Gamepad.current != null && Keyboard.current == null ? InputDeviceKind.Gamepad : InputDeviceKind.KeyboardMouse;
            Begin(world.ActionReader, world.Rules.Actions);
        }

        public void Begin(PlayerActionReader reader)
        {
            Begin(reader, null);
        }

        public void Begin(PlayerActionReader reader, ActionRules actions)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            Unsubscribe();
            _reader = reader;
            _weapon = reader.Weapon;
            if (actions != null)
            {
                Steps.Restart(actions);
            }
            else
            {
                Steps.Restart();
            }

            _hasLastPosition = false;
            _pendingHits = 0;
            _reloadStarted = false;
            _completedSeconds = 0f;
            _running = true;
            enabled = true;
            Subscribe();
            PublishStatus(_device);
            Debug.Log(LogTag + " started at " + Steps.Current, this);
        }

        public void Tick(float deltaSeconds, PlayerActionState state, Vector3 playerPosition, InputDeviceKind device)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            if (!_running)
            {
                return;
            }

            if (Steps.IsComplete)
            {
                _completedSeconds += deltaSeconds;
                if (_completedSeconds >= Spec.CompletedDisplaySeconds)
                {
                    Stop();
                }

                return;
            }

            var moved = 0f;
            if (_hasLastPosition)
            {
                var delta = playerPosition - _lastPosition;
                delta.y = 0f;
                moved = delta.magnitude;
            }

            _lastPosition = playerPosition;
            _hasLastPosition = true;

            var observation = new TutorialObservation(deltaSeconds, moved, _pendingHits, ActionsOf(state, _reloadStarted));
            _pendingHits = 0;
            _reloadStarted = false;

            var finished = Steps.Current;
            if (Steps.Observe(observation))
            {
                Debug.Log(LogTag + " finished " + finished + (Steps.IsComplete ? "; all done" : "; next " + Steps.Current), this);
                if (Steps.IsComplete)
                {
                    Complete();
                }
            }

            PublishStatus(device);
        }

        public void Stop()
        {
            Unsubscribe();
            _running = false;
            ClearStatus();
            enabled = false;
        }

        public static string ActionPathFor(string step)
        {
            switch (step)
            {
                case TutorialStep.Move:
                    return InputActionPaths.Move;
                case TutorialStep.Aim:
                    return InputActionPaths.Aim;
                case TutorialStep.Shoot:
                    return InputActionPaths.Attack;
                case TutorialStep.Reload:
                    return InputActionPaths.Reload;
                case TutorialStep.Crouch:
                    return InputActionPaths.Crouch;
                case TutorialStep.Cover:
                    return InputActionPaths.Cover;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step), step, "unknown tutorial step");
            }
        }

        private List<string> ActionsOf(PlayerActionState state, bool reloadStarted)
        {
            _actions.Clear();
            if (state.IsAiming)
            {
                _actions.Add(TutorialAction.Aim);
            }

            if (reloadStarted || state.IsReloading)
            {
                _actions.Add(TutorialAction.Reload);
            }

            if (state.IsCrouching)
            {
                _actions.Add(TutorialAction.Crouch);
            }

            if (state.IsInCover)
            {
                _actions.Add(TutorialAction.Cover);
            }

            return _actions;
        }

        private TutorialStepsSpec LoadSpec()
        {
            return KitTuning.Load(c => c.TutorialTuning, TutorialStepsJson.ResourcePath, TutorialStepsJson.Parse, TutorialStepsSpec.Default);
        }

        private void Complete()
        {
            Unsubscribe();
            _completedSeconds = 0f;
            try
            {
                _store.MarkCompleted();
            }
            catch (Exception e)
            {
                // 書けなくても今回の完了は出す。次に射撃場へ入るとまた出るだけで済む
                Debug.LogError(LogTag + " could not save that the tutorial was completed: " + e.Message, this);
            }
        }

        private void PublishStatus(InputDeviceKind device)
        {
            var status = new TutorialStatus(Steps, Steps.IsComplete ? null : ActionPathFor(Steps.Current), device);
            if (_status == status)
            {
                return;
            }

            _status = status;
            CampaignSignals.Tutorial.Publish(status);
        }

        private void ClearStatus()
        {
            if (_status.HasValue)
            {
                // 後から別の側が出した段階まで消さない
                CampaignSignals.Tutorial.ClearIfCurrent(_status);
                _status = null;
            }
        }

        private void Subscribe()
        {
            if (_subscribed || Steps.IsComplete)
            {
                return;
            }

            CombatEvents.HitConfirmed += OnHitConfirmed;
            if (_weapon != null)
            {
                _weapon.ReloadStarted += OnReloadStarted;
            }

            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            CombatEvents.HitConfirmed -= OnHitConfirmed;

            // 破棄済みでも C# のオブジェクトは残っているので、購読は外せる
            if (!ReferenceEquals(_weapon, null))
            {
                _weapon.ReloadStarted -= OnReloadStarted;
            }

            _subscribed = false;
        }

        private void StopWaiting()
        {
            if (!ReferenceEquals(_waitingBootstrap, null))
            {
                _waitingBootstrap.Built -= OnBuilt;
                _waitingBootstrap = null;
            }
        }

        private void OnHitConfirmed(HitConfirm confirm)
        {
            _pendingHits++;
        }

        private void OnReloadStarted(Weapon weapon)
        {
            _reloadStarted = true;
        }

        private InputAction[] ResolveDeviceActions()
        {
            var actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogWarning(LogTag + " no project-wide Input Actions; the key hints stay on keyboard and mouse", this);
                return Array.Empty<InputAction>();
            }

            var resolved = new InputAction[_deviceActionPaths.Length];
            for (var i = 0; i < resolved.Length; i++)
            {
                resolved[i] = actions.FindAction(_deviceActionPaths[i]);
            }

            return resolved;
        }
    }
}
