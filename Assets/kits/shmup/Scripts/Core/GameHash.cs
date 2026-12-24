using System;
using System.Numerics;
using GameKit.Core;

namespace Shmup.Core
{
    // 記録と再生で比べるハッシュ。見た目だけに効く値 (visualId・コマ送りの表・点滅の秒) と 1 フレームに回す刻みの上限は入れない。
    // 入れると、絵を差し替えただけで前に残した記録を再生できなくなるため。
    public static class GameHash
    {
        public static ulong State(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var hash = StateHash.Empty
                .Add(game.Steps)
                .Add((int)game.Outcome)
                .Add(game.Score)
                .Add(game.Grazes)
                .Add(game.ShotCooldown);

            var player = game.Player;
            hash = Add(hash, player.Position)
                .Add(player.Lives)
                .Add(player.Bombs)
                .Add(player.BombSeconds)
                .Add(player.Focused)
                .Add(player.HitInvulnerability.RemainingSeconds);

            hash = hash.Add(game.Boss != null ? game.Boss.Index : -1).Add(game.Enemies.Count);
            foreach (var enemy in game.Enemies)
            {
                hash = Add(hash.Add(enemy.Index).Add(enemy.Spec.Id).Add(enemy.IsBoss), enemy.Position)
                    .Add(enemy.Phase)
                    .Add(enemy.Health.Current)
                    .Add(enemy.PhaseSeconds)
                    .Add(enemy.SinceHit);
            }

            hash = Add(hash, game.EnemyBullets);
            hash = Add(hash, game.Shots);
            hash = Add(hash, game.FocusShots);
            return hash.Value;
        }

        public static ulong Content(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            var spec = content.Spec;
            var hash = StateHash.Empty
                .Add(spec.StepsPerSecond)
                .Add(spec.FieldWidth)
                .Add(spec.FieldHeight)
                .Add(spec.FieldMargin)
                .Add(spec.EnemyBulletCapacity)
                .Add(spec.ShotCapacity);
            hash = Add(hash, spec.PlayerStart)
                .Add(spec.PlayerEdge)
                .Add(spec.MoveSpeed)
                .Add(spec.FocusSpeed)
                .Add(spec.StickDeadZone)
                .Add(spec.HitRadius)
                .Add(spec.GrazeRadius)
                .Add(spec.Lives)
                .Add(spec.Bombs)
                .Add(spec.BombSeconds)
                .Add(spec.HitInvincibleSeconds)
                .Add(spec.GrazeScore)
                .Add(spec.PhaseClearsBullets);
            hash = Add(hash, spec.Shot);
            hash = Add(hash, spec.FocusShot);

            var patterns = content.Patterns.Patterns;
            hash = hash.Add(patterns.Count);
            foreach (var pattern in patterns)
            {
                hash = hash.Add(pattern.Id)
                    .Add((int)pattern.Kind)
                    .Add(pattern.Count)
                    .Add(pattern.Angle)
                    .Add(pattern.Spread)
                    .Add(pattern.Spin)
                    .Add(pattern.Speed)
                    .Add(pattern.Acceleration)
                    .Add(pattern.AngularVelocity)
                    .Add(pattern.Radius)
                    .Add(pattern.Interval)
                    .Add(pattern.Repeat)
                    .Add(pattern.Steps.Count);
                foreach (var step in pattern.Steps)
                {
                    hash = hash.Add(step.PatternId).Add(step.Delay);
                }
            }

            var kinds = content.Enemies.Kinds;
            hash = hash.Add(kinds.Count);
            foreach (var kind in kinds)
            {
                hash = hash.Add(kind.Id).Add(kind.Radius).Add(kind.Speed).Add(kind.Score).Add(kind.Phases.Count);
                foreach (var phase in kind.Phases)
                {
                    hash = hash.Add(phase.Health).Add(phase.PatternId).Add(phase.Seconds).Add(phase.Rest);
                }
            }

            var stage = content.Stage;
            hash = hash.Add(stage.Spawns.Count);
            foreach (var spawn in stage.Spawns)
            {
                hash = Add(hash, spawn);
            }

            return Add(hash, stage.Boss).Value;
        }

        private static StateHash Add(StateHash hash, Vector2 value)
        {
            return hash.Add(value.X).Add(value.Y);
        }

        private static StateHash Add(StateHash hash, BulletPool pool)
        {
            hash = hash.Add(pool.Count).Add(pool.Dropped);
            for (var i = 0; i < pool.Count; i++)
            {
                hash = Add(hash, pool.PositionOf(i))
                    .Add(pool.SpeedOf(i))
                    .Add(pool.HeadingDegreesOf(i))
                    .Add(pool.RadiusOf(i))
                    .Add(pool.GrazedOf(i));
            }

            return hash;
        }

        private static StateHash Add(StateHash hash, ShotSpec shot)
        {
            return hash.Add(shot.Count)
                .Add(shot.Spread)
                .Add(shot.Gap)
                .Add(shot.Speed)
                .Add(shot.Damage)
                .Add(shot.Interval)
                .Add(shot.Radius);
        }

        private static StateHash Add(StateHash hash, SpawnSpec spawn)
        {
            hash = hash.Add(spawn.At).Add(spawn.EnemyId).Add(spawn.Path.Count);
            foreach (var point in spawn.Path)
            {
                hash = Add(hash, point);
            }

            return hash;
        }
    }
}
