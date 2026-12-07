using System;

namespace GameKit.Core.Surfaces
{
    // 位置の差から動きを測るので、自分で動かすキャラ・NavMesh で動く敵・ネットワークで補間して表示する他人のどれにも同じ規則で使える。
    public sealed class FootstepCadence
    {
        private float _progress;

        // 生成直後の最初の接地は空中から降りたのか分からないので、着地にしないよう null から始める。
        private bool? _wasGrounded;
        private float _airFallSpeed;
        private float _stillSeconds;
        private float _secondsSinceVerticalMove;

        public FootstepCadence()
            : this(FootstepCadenceSpec.Default)
        {
        }

        public FootstepCadence(FootstepCadenceSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _progress = spec.FirstStepProgress;
        }

        public FootstepCadenceSpec Spec { get; }

        public float Progress => _progress;

        // しゃがんだままダッシュはしないので、しゃがみをダッシュより先に見る。
        public float StrideFor(bool crouching, bool sprinting)
        {
            if (crouching)
            {
                return Spec.CrouchStride;
            }

            return sprinting ? Spec.SprintStride : Spec.WalkStride;
        }

        public float VolumeFor(bool crouching, bool sprinting)
        {
            if (crouching)
            {
                return Spec.CrouchVolume;
            }

            return sprinting ? Spec.SprintVolume : Spec.WalkVolume;
        }

        public float IntervalFor(float horizontalSpeed, bool crouching, bool sprinting)
        {
            RequireNonNegativeFinite(horizontalSpeed, nameof(horizontalSpeed));
            if (horizontalSpeed < Spec.StillSpeed)
            {
                return float.PositiveInfinity;
            }

            return StrideFor(crouching, sprinting) / horizontalSpeed;
        }

        public float LandingVolume(float fallSpeed)
        {
            if (float.IsNaN(fallSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(fallSpeed), fallSpeed, "fallSpeed must not be NaN");
            }

            if (fallSpeed < Spec.MinLandingFallSpeed)
            {
                return 0f;
            }

            var t = (fallSpeed - Spec.MinLandingFallSpeed) / (Spec.HardLandingFallSpeed - Spec.MinLandingFallSpeed);
            return Spec.MinLandingVolume + ((1f - Spec.MinLandingVolume) * Math.Min(t, 1f));
        }

        public bool IsSprintingBySpeed(float horizontalSpeed, float walkSpeed)
        {
            RequireNonNegativeFinite(horizontalSpeed, nameof(horizontalSpeed));
            SpecGuard.PositiveFinite(walkSpeed, nameof(walkSpeed));
            return horizontalSpeed > walkSpeed * Spec.SprintSpeedRatio;
        }

        public FootstepCue Advance(float horizontalDistance, float verticalDistance, float deltaSeconds, bool grounded, bool crouching, bool sprinting)
        {
            RequireNonNegativeFinite(horizontalDistance, nameof(horizontalDistance));
            if (float.IsNaN(verticalDistance) || float.IsInfinity(verticalDistance))
            {
                throw new ArgumentOutOfRangeException(nameof(verticalDistance), verticalDistance, "verticalDistance must be finite");
            }

            RequireNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (deltaSeconds == 0f)
            {
                return FootstepCue.None;
            }

            var distance = Math.Sqrt((horizontalDistance * (double)horizontalDistance) + (verticalDistance * (double)verticalDistance));
            if (distance > Spec.TeleportDistance)
            {
                Reset();
                _wasGrounded = grounded;
                return FootstepCue.None;
            }

            // tick ごとにしか動かないキャラ (ネット対戦の自分) は、tick の無いフレームで縦の動きが 0 になり、tick のフレームで
            // 1 tick ぶんまとめて動く。このフレームの秒数だけで割ると速さが大きく出るので、空中で前に縦に動いてからの秒数で割る。
            // 接地中は数えない (止まって立っている間の秒数で、次の落下の速さが小さく出るため)
            var fallSeconds = _secondsSinceVerticalMove + deltaSeconds;
            var fallSpeed = verticalDistance != 0f ? Math.Max(0f, -verticalDistance / fallSeconds) : 0f;
            _secondsSinceVerticalMove = grounded || verticalDistance != 0f ? 0f : fallSeconds;

            if (!grounded)
            {
                // 縦に動かなかったフレームで上書きすると、直前の落下の速さが消える
                if (verticalDistance != 0f)
                {
                    _airFallSpeed = fallSpeed;
                }

                _wasGrounded = false;
                return FootstepCue.None;
            }

            var landed = _wasGrounded == false;
            _wasGrounded = true;
            if (landed)
            {
                // 地面に当たったフレームは途中で止まるので、その前の空中のフレームの速さも見る
                var landingSpeed = Math.Max(fallSpeed, _airFallSpeed);
                _airFallSpeed = 0f;
                var landingVolume = LandingVolume(landingSpeed);
                if (landingVolume > 0f)
                {
                    // 着地音と足音を重ねないよう、次の足音まで歩幅をまるごと 1 つ待つ。
                    _progress = 0f;
                    return new FootstepCue(FootstepCueKind.Landing, landingVolume);
                }
            }

            if (horizontalDistance / deltaSeconds < Spec.StillSpeed)
            {
                _stillSeconds += deltaSeconds;
                if (_stillSeconds >= Spec.StopSeconds)
                {
                    _progress = Spec.FirstStepProgress;
                }

                return FootstepCue.None;
            }

            _stillSeconds = 0f;
            _progress += horizontalDistance / StrideFor(crouching, sprinting);
            if (_progress < 1f)
            {
                return FootstepCue.None;
            }

            // 引っかかりで 1 フレームが長くても、鳴らすのは 1 回だけにして端数を次へ持ち越す
            _progress %= 1f;
            return new FootstepCue(FootstepCueKind.Footstep, VolumeFor(crouching, sprinting));
        }

        public void Reset()
        {
            _progress = Spec.FirstStepProgress;
            _wasGrounded = null;
            _airFallSpeed = 0f;
            _stillSeconds = 0f;
            _secondsSinceVerticalMove = 0f;
        }

        private static void RequireNonNegativeFinite(float value, string name)
        {
            if (!SpecGuard.IsNonNegativeFinite(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be finite and not negative");
            }
        }
    }
}
