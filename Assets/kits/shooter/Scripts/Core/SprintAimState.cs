using GameKit.Core;

namespace Shooter.Core
{
    // オフラインの GameBootstrap.WireAds と同じ決め方を、構えと走りを 1 か所で読む NetV2 のプレイヤーのために持つ。
    public sealed class SprintAimState
    {
        private readonly SprintInput _sprint;
        private bool _wasAiming;
        private bool _wasRunning;

        public SprintAimState(SprintInput sprint)
        {
            _sprint = sprint ?? throw new System.ArgumentNullException(nameof(sprint));
        }

        // 走り出して解いた構えは、押したままでは戻さない。
        public bool IsAimCancelled { get; private set; }

        // 近接武器は構えのボタンを投げに使うので、走りと取り合わせない。
        public static bool Conflicts(SprintWhileAiming rule, bool aiming, WeaponSpec held)
        {
            return rule != SprintWhileAiming.Both && aiming && (held == null || !held.IsMelee);
        }

        public void ReadAim(bool isHeld, bool wasPressed)
        {
            if (!isHeld || wasPressed)
            {
                IsAimCancelled = false;
            }
        }

        // aiming は走りと取り合う構えだけ、canRun は押せば実際に走り出せるかを渡す。
        public bool Update(
            SprintWhileAiming rule, bool aiming, bool canRun, HoldMode mode, System.Numerics.Vector2 move, bool isPressed, bool wasPressed)
        {
            var conflicts = rule != SprintWhileAiming.Both && aiming;
            if (conflicts && (!_wasAiming || rule == SprintWhileAiming.Blocked))
            {
                _sprint.Release(SprintInput.ReasonAim);
                isPressed = false;
                wasPressed = false;
            }

            var sprint = _sprint.Update(mode, move, isPressed, wasPressed);
            var running = sprint && canRun && move.LengthSquared() >= SprintInput.MoveThreshold * SprintInput.MoveThreshold;

            // 撃ち方が一時的に止めている構え (aiming が false) も解くのは、止めが終わったときに後から押した走りを解かないため。
            if (running && !_wasRunning && rule == SprintWhileAiming.CancelsAim)
            {
                IsAimCancelled = true;
            }

            _wasRunning = running;
            _wasAiming = aiming && !IsAimCancelled;
            return sprint;
        }
    }
}
