using System.Numerics;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Protocol;

namespace Shooter.Server.Tests
{
    // 振り始めた入力の次の入力を進めた後から、当たりの瞬間までに踏み込みの距離を振る向きへ進む
    public sealed partial class ServerMeleeTests
    {
        // 当たりの瞬間 0.2 秒 (12 tick) までに 0.6 m 踏み込む
        private static readonly MeleeSpec _lungeSpec = new MeleeSpec(
            damage: 30, reach: 2f, arcDegrees: 90f, swingSeconds: 0.5f, cooldownSeconds: 0.4f, impactSeconds: 0.2f, lungeDistance: 0.6f);

        [Test]
        public void ASwingLungesItsDistanceTowardTheFacingByTheImpact()
        {
            Start(MeleeRules(), _lungeSpec);
            Join(1);
            Join(2);
            Step(0.2f);
            Hold(1, InputButtons.None, 30);
            var start = Position(1);

            Press(1);
            Assert.That(Position(1).X, Is.EqualTo(start.X).Within(1e-4f), "the pressed input itself does not lunge");
            Hold(1, InputButtons.None, 1);
            Assert.That(Position(1).X, Is.EqualTo(start.X).Within(1e-4f), "the lunge starts after the next input");
            Hold(1, InputButtons.None, 30);

            var moved = Position(1) - start;
            Assert.That(moved.X, Is.EqualTo(0.6f).Within(1e-3f), _log.ToString());
            Assert.That(moved.Z, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(_log.ToString(), Does.Contain("[Net] lunge owner=1 tick=" + (_inputTick - 31) + " started velocity="));
        }

        [Test]
        public void ASwingWithoutALungeStaysInPlace()
        {
            StartWithTwo();
            Hold(1, InputButtons.None, 30);
            var start = Position(1);

            Swing(1);

            Assert.That(Position(1).X, Is.EqualTo(start.X).Within(1e-4f));
            Assert.That(_log.ToString(), Does.Not.Contain("[Net] lunge"));
        }

        [Test]
        public void TheOwnerSnapshotCarriesTheLungeSoThePredictionCanReplayIt()
        {
            Start(MeleeRules(), _lungeSpec);
            Join(1);
            Join(2);
            Step(0.2f);

            // 出現した直後はまだ落ちていて、空中で振っても踏み込まないので、着地してから振る
            Hold(1, InputButtons.None, 30);
            Press(1);
            Hold(1, InputButtons.None, 3);

            Assert.That(_movement.TryGetState(1, out var state), Is.True);
            Assert.That(state.IsLunging, Is.True);
            Assert.That(OwnerSnapshotOf(1).Owner.Lunge, Is.EqualTo(state.Lunge));
            Assert.That(OwnerSnapshotOf(2).Owner.Lunge.IsLunging, Is.False, "only the one who lunges is told");
            Assert.That(state.Lunge.SecondsLeft, Is.EqualTo(0.2f - (2 * _tickSeconds)).Within(1e-5f));
        }

        [Test]
        public void ASwingPressedWhileFallingDoesNotLunge()
        {
            Start(MeleeRules(), _lungeSpec);
            Join(1);
            Join(2);
            Hold(1, InputButtons.None, 30);
            Assert.That(_movement.TryGetState(1, out var standing), Is.True);
            _movement.Teleport(1, standing.Position + new Vector3(0f, 4f, 0f));
            Hold(1, InputButtons.None, 10);

            Press(1);
            Hold(1, InputButtons.None, 3);

            Assert.That(_movement.TryGetState(1, out var state), Is.True);
            Assert.That(state.IsGrounded, Is.False);
            Assert.That(state.IsLunging, Is.False, "an airborne swing keeps the fall instead of sliding forward");
            Assert.That(state.Velocity.Y, Is.LessThan(-1f), "gravity keeps building up");
        }

        [Test]
        public void ACooldownRefusedPressDoesNotLunge()
        {
            Start(MeleeRules(), _lungeSpec);
            Join(1);
            Join(2);
            Step(0.2f);
            Press(1);
            Hold(1, InputButtons.None, 40);
            var start = Position(1);

            // 振り終えて 0.4 秒待つ間 (0.5 秒 + 0.4 秒の内) にもう一度押す
            Press(1);
            Hold(1, InputButtons.None, 20);

            Assert.That(Position(1).X, Is.EqualTo(start.X).Within(1e-4f));
            Assert.That(Count(_log.ToString(), "[Net] lunge"), Is.EqualTo(1));
        }

        private Vector3 Position(int id)
        {
            Assert.That(_movement.TryGetState(id, out var state), Is.True);
            return state.Position;
        }

        private SnapshotMessage OwnerSnapshotOf(int receiverId)
        {
            var snapshot = new SnapshotMessage();
            foreach (var player in _match.Players)
            {
                snapshot.Players.Add().PlayerId = player.PlayerId;
            }

            Assert.That(_match.TryGetPlayer(receiverId, out var receiver), Is.True);
            _movement.Contribute(snapshot, receiver);
            return snapshot;
        }
    }
}
