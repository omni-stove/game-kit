using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class TutorialSteps : ITutorialProgress
    {
        public static IReadOnlyList<string> Order { get; } = new[]
        {
            TutorialStep.Move,
            TutorialStep.Aim,
            TutorialStep.Shoot,
            TutorialStep.Reload,
            TutorialStep.Crouch,
            TutorialStep.Cover,
        };

        private readonly TutorialStepsSpec _spec;

        private static readonly IReadOnlyList<string> _orderWithoutCover = Without(TutorialStep.Cover);

        private IReadOnlyList<string> _steps = Order;
        private int _index;
        private float _movedMeters;
        private float _aimedSeconds;
        private int _hits;

        public TutorialSteps(
            float moveMeters = TutorialStepsSpec.DefaultMoveMeters,
            float aimSeconds = TutorialStepsSpec.DefaultAimSeconds,
            int hitsRequired = TutorialStepsSpec.DefaultHitsRequired,
            float teleportMeters = TutorialStepsSpec.DefaultTeleportMeters)
            : this(new TutorialStepsSpec(moveMeters, aimSeconds, hitsRequired, teleportMeters))
        {
        }

        public TutorialSteps(TutorialStepsSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public TutorialStepsSpec Spec => _spec;

        public float MoveMeters => _spec.MoveMeters;

        public float AimSeconds => _spec.AimSeconds;

        public int HitsRequired => _spec.HitsRequired;

        // ルールで切った動作の段は、終えられないので含めない。
        public IReadOnlyList<string> Steps => _steps;

        public bool IsComplete => _index >= _steps.Count;

        public int CurrentIndex => _index;

        public string Current
        {
            get
            {
                if (IsComplete)
                {
                    throw new InvalidOperationException("the tutorial is complete; there is no current step");
                }

                return _steps[_index];
            }
        }

        public int Hits => _hits;

        public float StepProgress
        {
            get
            {
                if (IsComplete)
                {
                    return 1f;
                }

                switch (Current)
                {
                    case TutorialStep.Move:
                        return Math.Min(1f, _movedMeters / _spec.MoveMeters);
                    case TutorialStep.Aim:
                        return _spec.AimSeconds > 0f ? Math.Min(1f, _aimedSeconds / _spec.AimSeconds) : 0f;
                    case TutorialStep.Shoot:
                        return Math.Min(1f, (float)_hits / _spec.HitsRequired);
                    default:
                        return 0f;
                }
            }
        }

        public static bool ShouldStart(bool alreadyCompleted, bool requestedFromMenu)
        {
            return requestedFromMenu || !alreadyCompleted;
        }

        // 移動と射撃は行動でなく距離と命中の数で進むので、待つ行動が無く null を返す。
        public static string ActionFor(string step)
        {
            switch (step)
            {
                case TutorialStep.Move:
                case TutorialStep.Shoot:
                    return null;
                case TutorialStep.Aim:
                    return TutorialAction.Aim;
                case TutorialStep.Reload:
                    return TutorialAction.Reload;
                case TutorialStep.Crouch:
                    return TutorialAction.Crouch;
                case TutorialStep.Cover:
                    return TutorialAction.Cover;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step), step, "unknown tutorial step");
            }
        }

        public bool Observe(TutorialObservation observation)
        {
            if (IsComplete)
            {
                return false;
            }

            if (!IsStepDone(observation))
            {
                return false;
            }

            _index++;
            ResetCounts();
            return true;
        }

        public void Restart()
        {
            Restart(Order);
        }

        public void Restart(ActionRules actions)
        {
            Restart(OrderFor(actions));
        }

        public static IReadOnlyList<string> OrderFor(ActionRules actions)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            return actions.Cover == Cover.On ? Order : _orderWithoutCover;
        }

        private bool IsStepDone(TutorialObservation observation)
        {
            var step = Current;
            switch (step)
            {
                case TutorialStep.Move:
                    // 位置を移されたときの跳びは歩いた距離に入れない
                    if (observation.MovedMeters <= _spec.TeleportMeters)
                    {
                        _movedMeters += observation.MovedMeters;
                    }

                    return _movedMeters >= _spec.MoveMeters;
                case TutorialStep.Aim:
                    if (!observation.Saw(TutorialAction.Aim))
                    {
                        return false;
                    }

                    _aimedSeconds += observation.DeltaSeconds;
                    return _aimedSeconds >= _spec.AimSeconds;
                case TutorialStep.Shoot:
                    _hits = (int)Math.Min((long)_hits + observation.Hits, _spec.HitsRequired);
                    return _hits >= _spec.HitsRequired;
                case TutorialStep.Reload:
                case TutorialStep.Crouch:
                case TutorialStep.Cover:
                    return observation.Saw(ActionFor(step));
                default:
                    throw new InvalidOperationException("unknown tutorial step " + step);
            }
        }

        private void Restart(IReadOnlyList<string> steps)
        {
            _steps = steps;
            _index = 0;
            ResetCounts();
        }

        private static string[] Without(string removed)
        {
            var steps = new List<string>(Order.Count);
            foreach (var step in Order)
            {
                if (!string.Equals(step, removed, StringComparison.Ordinal))
                {
                    steps.Add(step);
                }
            }

            return steps.ToArray();
        }

        private void ResetCounts()
        {
            _movedMeters = 0f;
            _aimedSeconds = 0f;
            _hits = 0;
        }
    }
}
