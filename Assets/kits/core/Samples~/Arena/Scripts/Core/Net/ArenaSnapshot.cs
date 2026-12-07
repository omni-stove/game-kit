using System;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 部屋を立てた側が送る試合の様子。機体と弾は差分で、試合の状態・勝者・残り時間は小さいので毎回すべて送る。
    public sealed class ArenaSnapshot : DeltaSnapshot<ArenaSnapshot>
    {
        // SnapshotList が数を 1 バイトで送り、ShotRow が撃った機体の id を 1 バイトで送るため。
        public const int MaxRobots = byte.MaxValue;

        // SnapshotList が数を 1 バイトで送るため。
        public const int MaxShots = byte.MaxValue;

        public ArenaSnapshot()
        {
            Robots = new SnapshotList<RobotRow>(MaxRobots, "robot");
            Shots = new SnapshotList<ShotRow>(MaxShots, "shot");
        }

        public GameModeState State { get; set; }

        // 引き分けか決着していなければ null。
        public Side? Winner { get; set; }

        public float RemainingSeconds { get; set; }

        public SnapshotList<RobotRow> Robots { get; }

        public SnapshotList<ShotRow> Shots { get; }

        // game の今の様子で埋める。弾の id は ids が撃たれてから消えるまで同じ値を返す。tick と基準は呼ぶ側が入れる。
        public void Capture(Game game, ShotIds ids)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            // 機体は欠けると試合の見た目が変わるので、弾と違って黙って落とさずに断る。
            if (game.Robots.Count > MaxRobots)
            {
                throw new ArgumentException("a snapshot carries at most " + MaxRobots + " robots, but the game has " + game.Robots.Count, nameof(game));
            }

            State = game.State;
            Winner = game.Winner;
            RemainingSeconds = Math.Max(0f, game.RemainingSeconds);
            Robots.Clear();
            foreach (var robot in game.Robots)
            {
                ref var row = ref Robots.Add();
                var down = game.DownOf(robot.Id);
                row.Id = robot.Id;
                row.Position = robot.Position;
                row.Facing = robot.Facing;
                row.Health = Math.Max(0, robot.Health.Current);
                row.MaxHealth = robot.Health.Max;
                row.DownValue = down.Value;
                row.DownState = down.State;
                row.Present = RobotRow.All;
            }

            ids.Update(game.Projectiles);
            Shots.Clear();
            foreach (var shot in game.Projectiles)
            {
                // 数の上限を超えた弾は見た目だけの欠けなので、試合を止めずに送らない。
                if (!shot.IsAlive || Shots.Count == MaxShots)
                {
                    continue;
                }

                ref var row = ref Shots.Add();
                row.Id = ids.IdOf(shot);
                row.Position = shot.Position;
                row.Direction = shot.Direction;
                row.OwnerId = shot.OwnerId;
                row.Radius = shot.HitRadius;
                row.IsBurst = shot.IsBurst;
                row.Present = ShotRow.All;
            }
        }

        protected override void ClearParts()
        {
            State = GameModeState.Waiting;
            Winner = null;
            RemainingSeconds = 0f;
            Robots.Clear();
            Shots.Clear();
        }

        protected override void CopyPartsFrom(ArenaSnapshot other)
        {
            State = other.State;
            Winner = other.Winner;
            RemainingSeconds = other.RemainingSeconds;
            Robots.CopyFrom(other.Robots);
            Shots.CopyFrom(other.Shots);
        }

        protected override bool CanFillPartsFrom(ArenaSnapshot baseline)
        {
            return Robots.CanFillFrom(baseline.Robots) && Shots.CanFillFrom(baseline.Shots);
        }

        protected override void FillPartsFrom(ArenaSnapshot baseline)
        {
            Robots.FillFrom(baseline.Robots);
            Shots.FillFrom(baseline.Shots);
        }

        protected override void WriteParts(MessageWriter writer, ArenaSnapshot baseline)
        {
            writer.WriteByte((byte)State);
            writer.WriteByte(WinnerWire.Of(Winner));
            writer.WriteSingle(RemainingSeconds);
            Robots.Write(writer, baseline?.Robots);
            Shots.Write(writer, baseline?.Shots);
        }

        protected override bool ReadParts(MessageReader reader, bool hasBaseline)
        {
            State = (GameModeState)reader.ReadByteBelow((int)GameModeState.Ended + 1, "match state");
            Winner = WinnerWire.Read(reader);
            RemainingSeconds = reader.ReadFiniteSingleBetween(0f, float.MaxValue, "remaining seconds");
            Robots.Read(reader, hasBaseline);
            Shots.Read(reader, hasBaseline);
            return Robots.IsComplete && Shots.IsComplete;
        }
    }
}
