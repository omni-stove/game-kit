using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Protocol;

namespace Shooter.NetV2.Tests
{
    public sealed class LungePredictionTests
    {
        private const float _tickSeconds = 1f / TickClock.DefaultTickRate;
        private static readonly Vector3 _spawn = new Vector3(0f, 1.25f, 0f);
        private static readonly MeleeSpec _spec = new MeleeSpec(50, 2f, 90f, 0.5f, 0.4f, 0.2f, 0.75f);

        [Test]
        public void TheOwnersRowCarriesTheLungeFromTheOwnerSnapshot()
        {
            var row = new PlayerSnapshot { Position = new Vector3(1f, 2f, 3f) };
            var lunge = CharacterLungeState.Resume(new Vector3(0f, 0f, 3.75f), 0.1f);

            Assert.That(SnapshotMotion.ToState(row, CharacterKnockbackState.None, lunge).Lunge, Is.EqualTo(lunge));
            Assert.That(SnapshotMotion.ToState(row).IsLunging, Is.False, "other players' rows have no lunge");
        }

        [Test]
        public void CompletingTheServersStateKeepsItsLunge()
        {
            var lunge = CharacterLungeState.Resume(new Vector3(3f, 0f, 0f), 0.15f);
            var authoritative = new CharacterMotorState(_spawn, Vector3.Zero, true, false).WithLunge(lunge);
            var simulation = NewSimulation();

            var completed = SnapshotMotion.Complete(authoritative, default, simulation.Water, simulation.Body.Geometry);

            Assert.That(completed.Lunge, Is.EqualTo(lunge));
            Assert.That(SnapshotMotion.WithWallRun(authoritative, CharacterWallRunState.None).Lunge, Is.EqualTo(lunge));
        }

        // サーバーは押した入力 (tick 40) の次の入力を進めた後に踏み込みを始め (ServerMovement.Lunge)、
        // 持ち主の予測は振り始めを tick 40 の後に決めて tick 41 の入力に載せる (ClientMatch.QueueLunge)
        [Test]
        public void ALungeQueuedForTheNextInputMatchesTheServerWithoutACorrection()
        {
            var server = NewSimulation();
            var client = new OwnerPrediction(NewSimulation());
            var state = new CharacterMotorState(_spawn, Vector3.Zero, false, false);
            for (var i = 0; i < 30; i++)
            {
                state = server.Step(state, Input(i, Vector2.Zero));
            }

            client.Start(29, state);
            var lunge = CharacterLungeState.Start(0f, _spec);
            var serverStates = new CharacterMotorState[80];
            for (var tick = 30; tick < 80; tick++)
            {
                var clientInput = Input(tick, Move(tick));
                var serverInput = Input(tick, Move(tick));
                if (tick == 41)
                {
                    clientInput = clientInput.WithLunge(lunge);
                    serverInput = serverInput.WithLunge(lunge);
                }

                client.Predict(Frame(tick, Move(tick)), clientInput);
                state = server.Step(state, serverInput);
                serverStates[tick] = state;
            }

            var lunged = false;
            for (var tick = 30; tick < 80; tick++)
            {
                lunged |= serverStates[tick].IsLunging;
                Assert.That(client.Reconcile(tick, serverStates[tick]).Outcome, Is.EqualTo(ReconcileOutcome.Matched), "tick " + tick);
            }

            Assert.That(lunged, Is.True);
        }

        [Test]
        public void ALungeTheClientDidNotPredictIsReplayedFromTheServersState()
        {
            var server = NewSimulation();
            var client = new OwnerPrediction(NewSimulation());
            var state = new CharacterMotorState(_spawn, Vector3.Zero, false, false);
            for (var i = 0; i < 30; i++)
            {
                state = server.Step(state, Input(i, Vector2.Zero));
            }

            client.Start(29, state);
            var serverStates = new CharacterMotorState[80];
            for (var tick = 30; tick < 80; tick++)
            {
                client.Predict(Frame(tick, Move(tick)), Input(tick, Move(tick)));
                state = server.Step(state, tick == 41 ? Input(tick, Move(tick)).WithLunge(CharacterLungeState.Start(0f, _spec)) : Input(tick, Move(tick)));
                serverStates[tick] = state;
            }

            Assert.That(client.Reconcile(41, serverStates[41]).Outcome, Is.EqualTo(ReconcileOutcome.Corrected), "the client did not know of the lunge");
            Assert.That(client.Current, Is.EqualTo(serverStates[79]), "the replay lunges the same way as the server");
        }

        private static Vector2 Move(int tick)
        {
            return new Vector2(MathF.Sin(tick * 0.2f), 1f);
        }

        private static InputFrame Frame(int tick, Vector2 move)
        {
            return new InputFrame(tick, move, 0f, InputButtons.None);
        }

        private static CharacterMotorInput Input(int tick, Vector2 move)
        {
            return SnapshotMotion.ToInput(Frame(tick, move), false, default);
        }

        private static CharacterMotorSimulation NewSimulation()
        {
            var world = new WorldMap(new[]
            {
                WorldCollider.Box(1, 0, WorldCollider.StaticGroup, new Vector3(0f, -0.5f, 0f), new Vector3(50f, 0.5f, 50f), Quaternion.Identity),
            });
            var settings = NetMotorSettings.Default;
            var body = new CharacterBody(new BvhWorldCollision(world), settings.Mover, settings.Stance);
            return new CharacterMotorSimulation(body, new PlayerMotor(settings.Motor), _tickSeconds, -50f);
        }
    }
}
