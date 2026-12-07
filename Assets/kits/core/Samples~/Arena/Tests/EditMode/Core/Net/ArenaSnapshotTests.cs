using System;
using System.Numerics;
using GameKit.Core;
using GameKit.Net;
using GameKit.Samples.Arena.Core.Net;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests.Net
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ArenaSnapshotTests
    {
        // tick 4 + 基準の tick 4 + 状態 1 + 勝者 1 + 残り時間 4
        private const int _headerBytes = 14;

        // id 4 + 部分のビット 2
        private const int _rowHeaderBytes = 6;

        // 位置 12 + 向き 12
        private const int _poseBytes = 24;

        // 体力 4 + 最大 4
        private const int _healthBytes = 8;

        // ダウン値 4 + 状態 1
        private const int _downBytes = 5;

        // 撃った機体 1 + 大きさ 4 + 弾けたか 1
        private const int _shotLookBytes = 6;

        private const int _fullRobotBytes = _rowHeaderBytes + _poseBytes + _healthBytes + _downBytes;
        private const int _fullShotBytes = _rowHeaderBytes + _poseBytes + _shotLookBytes;

        // 1 機目の x と、1 発の弾の z だけを変えられる様子。2 機目は動かない。
        internal static ArenaSnapshot Build(int tick, float firstX, float shotZ, bool withShot = true)
        {
            var snapshot = new ArenaSnapshot
            {
                Tick = tick,
                State = GameModeState.Playing,
                RemainingSeconds = 90f,
            };

            ref var first = ref snapshot.Robots.Add();
            first.Id = NetSeats.HostRobotId;
            first.Position = new Vector3(firstX, 0f, -4f);
            first.Facing = new Vector3(0f, 0f, 1f);
            first.Health = 100;
            first.MaxHealth = 120;
            first.DownValue = 10f;
            first.DownState = DownState.Standing;
            first.Present = RobotRow.All;

            ref var second = ref snapshot.Robots.Add();
            second.Id = NetSeats.GuestRobotId;
            second.Position = new Vector3(0f, 0f, 4f);
            second.Facing = new Vector3(0f, 0f, -1f);
            second.Health = 80;
            second.MaxHealth = 90;
            second.DownValue = 0f;
            second.DownState = DownState.GettingUp;
            second.Present = RobotRow.All;

            if (withShot)
            {
                ref var shot = ref snapshot.Shots.Add();
                shot.Id = 5;
                shot.Position = new Vector3(0f, 1f, shotZ);
                shot.Direction = new Vector3(0f, 0f, 1f);
                shot.OwnerId = NetSeats.HostRobotId;
                shot.Radius = 0.2f;
                shot.IsBurst = false;
                shot.Present = ShotRow.All;
            }

            return snapshot;
        }

        private static byte[] Write(ArenaSnapshot snapshot)
        {
            var writer = new MessageWriter();
            snapshot.Write(writer);
            return writer.ToArray();
        }

        private static ArenaSnapshot Read(byte[] bytes)
        {
            var snapshot = new ArenaSnapshot();
            var reader = new MessageReader(bytes);
            snapshot.Read(reader);
            reader.ExpectEnd();
            return snapshot;
        }

        private static ushort BitsAt(byte[] bytes, int at)
        {
            return (ushort)(bytes[at] | (bytes[at + 1] << 8));
        }

        [Test]
        public void AFullSnapshotCarriesEveryPartOfEveryRow()
        {
            var bytes = Write(Build(10, 1f, 2f));

            Assert.That(bytes.Length, Is.EqualTo(_headerBytes + 1 + (2 * _fullRobotBytes) + 1 + _fullShotBytes));
            Assert.That(bytes.Length, Is.EqualTo(138));
            Assert.That(BitConverter.ToInt32(bytes, 4), Is.EqualTo(DeltaSnapshot<ArenaSnapshot>.NoBaseline));
            Assert.That(BitsAt(bytes, _headerBytes + 1 + 4), Is.EqualTo(RobotRow.All));
        }

        [Test]
        public void AFullSnapshotReadsBackTheSameValues()
        {
            var read = Read(Write(Build(10, 1f, 2f)));

            Assert.That(read.IsComplete, Is.True);
            Assert.That(read.Tick, Is.EqualTo(10));
            Assert.That(read.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(read.Winner, Is.Null);
            Assert.That(read.RemainingSeconds, Is.EqualTo(90f));
            Assert.That(read.Robots[0].Position, Is.EqualTo(new Vector3(1f, 0f, -4f)));
            Assert.That(read.Robots[0].Health, Is.EqualTo(100));
            Assert.That(read.Robots[0].MaxHealth, Is.EqualTo(120));
            Assert.That(read.Robots[0].DownValue, Is.EqualTo(10f));
            Assert.That(read.Robots[1].DownState, Is.EqualTo(DownState.GettingUp));
            Assert.That(read.Shots[0].Id, Is.EqualTo(5));
            Assert.That(read.Shots[0].Position, Is.EqualTo(new Vector3(0f, 1f, 2f)));
            Assert.That(read.Shots[0].Radius, Is.EqualTo(0.2f));
        }

        [Test]
        public void ADeltaCarriesOnlyThePartsThatChanged()
        {
            var current = Build(11, 1.5f, 2.5f);
            current.Baseline = Build(10, 1f, 2f);

            var bytes = Write(current);

            // 1 機目は位置だけ、2 機目は何も、弾は位置だけが変わった。
            Assert.That(bytes.Length, Is.EqualTo(_headerBytes + 1 + (_rowHeaderBytes + _poseBytes) + _rowHeaderBytes + 1 + (_rowHeaderBytes + _poseBytes)));
            Assert.That(bytes.Length, Is.EqualTo(82));
            Assert.That(BitConverter.ToInt32(bytes, 4), Is.EqualTo(10));
            var firstBits = _headerBytes + 1 + 4;
            var secondBits = firstBits + 2 + _poseBytes + 4;
            var shotBits = secondBits + 2 + 1 + 4;
            Assert.That(BitsAt(bytes, firstBits), Is.EqualTo(RobotRow.PoseBit));
            Assert.That(BitsAt(bytes, secondBits), Is.EqualTo(0));
            Assert.That(BitsAt(bytes, shotBits), Is.EqualTo(ShotRow.PoseBit));
        }

        [Test]
        public void AnUnchangedDeltaCarriesOnlyTheHeaderAndTheRowIds()
        {
            var current = Build(11, 1f, 2f);
            current.Baseline = Build(10, 1f, 2f);

            Assert.That(Write(current).Length, Is.EqualTo(_headerBytes + 1 + (2 * _rowHeaderBytes) + 1 + _rowHeaderBytes));
            Assert.That(Write(current).Length, Is.EqualTo(34));
        }

        [Test]
        public void AHealthAndDownChangeSendsThosePartsOnly()
        {
            var current = Build(11, 1f, 2f);
            current.Robots[1].Health = 60;
            current.Robots[1].DownState = DownState.Standing;
            current.Baseline = Build(10, 1f, 2f);

            var bytes = Write(current);

            var secondBits = _headerBytes + 1 + _rowHeaderBytes + 4;
            Assert.That(BitsAt(bytes, secondBits), Is.EqualTo(RobotRow.HealthBit | RobotRow.DownBit));
            Assert.That(bytes.Length, Is.EqualTo(34 + _healthBytes + _downBytes));
        }

        [Test]
        public void ANewShotInADeltaIsSentWhole()
        {
            var current = Build(11, 1f, 2f);
            current.Baseline = Build(10, 1f, 2f, withShot: false);

            var bytes = Write(current);

            Assert.That(bytes.Length, Is.EqualTo(_headerBytes + 1 + (2 * _rowHeaderBytes) + 1 + _fullShotBytes));
            Assert.That(BitsAt(bytes, bytes.Length - _fullShotBytes + 4), Is.EqualTo(ShotRow.All));
        }

        [Test]
        public void ADeltaIsFilledFromItsBaseline()
        {
            var history = new SnapshotHistory<ArenaSnapshot>();
            history.Add(Read(Write(Build(10, 1f, 2f))));
            var current = Build(11, 1.5f, 2.5f);
            current.Robots[1].Health = 60;
            current.Baseline = Build(10, 1f, 2f);

            var received = Read(Write(current));
            Assert.That(received.IsComplete, Is.False);
            var latest = history.Add(received);

            Assert.That(latest, Is.Not.Null);
            Assert.That(latest.IsComplete, Is.True);
            Assert.That(latest.Robots[0].Position, Is.EqualTo(new Vector3(1.5f, 0f, -4f)));
            Assert.That(latest.Robots[0].Health, Is.EqualTo(100), "an unchanged part comes from the baseline");
            Assert.That(latest.Robots[0].DownValue, Is.EqualTo(10f));
            Assert.That(latest.Robots[1].Position, Is.EqualTo(new Vector3(0f, 0f, 4f)));
            Assert.That(latest.Robots[1].Health, Is.EqualTo(60));
            Assert.That(latest.Robots[1].MaxHealth, Is.EqualTo(90));
            Assert.That(latest.Shots[0].Position, Is.EqualTo(new Vector3(0f, 1f, 2.5f)));
            Assert.That(latest.Shots[0].Radius, Is.EqualTo(0.2f));
        }

        [Test]
        public void ADeltaWithoutItsBaselineIsNotShown()
        {
            var history = new SnapshotHistory<ArenaSnapshot>();
            var current = Build(11, 1.5f, 2.5f);
            current.Baseline = Build(10, 1f, 2f);

            Assert.That(history.Add(Read(Write(current))), Is.Null);
            Assert.That(history.Unresolved, Is.EqualTo(1));
        }

        [Test]
        public void TheWinnerAndTheEndAreSentInEverySnapshot()
        {
            var current = Build(11, 1f, 2f);
            current.State = GameModeState.Ended;
            current.Winner = Side.Bravo;
            current.Baseline = Build(10, 1f, 2f);

            var bytes = Write(current);
            var read = Read(bytes);

            Assert.That(bytes[8], Is.EqualTo((byte)GameModeState.Ended));
            Assert.That(bytes[9], Is.EqualTo(WinnerWire.Bravo));
            Assert.That(read.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(read.Winner, Is.EqualTo(Side.Bravo));
        }

        [Test]
        public void ARowWithAnUnknownDownStateIsRejected()
        {
            var bytes = Write(Build(10, 1f, 2f));

            // 1 機目のダウンの状態は、行の頭・位置と向き・体力・ダウン値の後にある。
            bytes[_headerBytes + 1 + _rowHeaderBytes + _poseBytes + _healthBytes + 4] = 3;

            Assert.Throws<MessageReadException>(() => Read(bytes));
        }

        [Test]
        public void CaptureTakesTheRobotsAndTheFlyingShotsOfAGame()
        {
            var game = new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, StageSpec.OpenId);
            game.Start();
            var fire = new InputFrame(Vector2.Zero, false, false, InputFrame.FireBit(0));
            // 銃は引き金から 0.1 秒遅れて出るので、出た後の刻みまで進める。
            for (var i = 0; i < 4; i++)
            {
                game.Step(fire, InputFrame.None, 1f / 30f);
            }

            var ids = new ShotIds();
            var snapshot = new ArenaSnapshot();
            snapshot.Capture(game, ids);

            Assert.That(snapshot.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(snapshot.Robots.Count, Is.EqualTo(2));
            Assert.That(snapshot.Robots[0].Position, Is.EqualTo(game.First().Position));
            Assert.That(snapshot.Robots[1].MaxHealth, Is.EqualTo(game.Second().Health.Max));
            Assert.That(snapshot.Shots.Count, Is.EqualTo(game.Projectiles.Count));
            Assert.That(snapshot.Shots.Count, Is.GreaterThan(0), "the gun fires after its delay");
            Assert.That(snapshot.Shots[0].Id, Is.EqualTo(ids.IdOf(game.Projectiles[0])));
        }

        [Test]
        public void ASnapshotCarriesARowForEveryRobotOfATwoOnTwo()
        {
            var game = new Game(
                Content.Default,
                new[]
                {
                    new Entrant(RobotCatalog.BastionId, Team.Alpha),
                    new Entrant(RobotCatalog.SwiftId, Team.Alpha),
                    new Entrant(RobotCatalog.BastionId, Team.Bravo),
                    new Entrant(RobotCatalog.SwiftId, Team.Bravo),
                },
                StageSpec.CrossfireId);
            game.Start();
            var fire = new InputFrame(Vector2.Zero, false, false, InputFrame.FireBit(0));
            for (var i = 0; i < 4; i++)
            {
                game.Step(new[] { InputFrame.None, InputFrame.None, InputFrame.None, fire }, 1f / 30f);
            }

            var snapshot = new ArenaSnapshot();
            snapshot.Capture(game, new ShotIds());
            snapshot.Tick = 1;
            var read = Read(Write(snapshot));

            Assert.That(read.Robots.Count, Is.EqualTo(4));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(read.Robots[i].Id, Is.EqualTo(i));
                Assert.That(read.Robots[i].Position, Is.EqualTo(game.RobotOf(i).Position));
            }

            Assert.That(read.Shots.Count, Is.GreaterThan(0));
            Assert.That(read.Shots[0].OwnerId, Is.EqualTo(3), "an owner past the second robot still reads");
        }

        [Test]
        public void AShotKeepsItsIdWhileItFliesAndTheIdIsForgottenWhenItIsGone()
        {
            var spec = Content.Default.Armory.ShotOf(Armory.NeedleGunId);
            var first = new Projectile(spec, NetSeats.HostRobotId, Vector3.Zero, Vector3.UnitZ);
            var second = new Projectile(spec, NetSeats.HostRobotId, Vector3.Zero, Vector3.UnitZ);
            var ids = new ShotIds();

            ids.Update(new[] { first });
            var firstId = ids.IdOf(first);
            ids.Update(new[] { first, second });

            Assert.That(ids.IdOf(first), Is.EqualTo(firstId));
            Assert.That(ids.IdOf(second), Is.Not.EqualTo(firstId));

            ids.Update(new[] { second });
            Assert.That(ids.Count, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => ids.IdOf(first));
        }
    }
}
