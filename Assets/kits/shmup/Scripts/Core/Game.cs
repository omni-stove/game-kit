using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;

namespace Shmup.Core
{
    // 1 ステージの進行。Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を機器無しで進めるため。
    // Step は固定の刻み 1 つ分を進める。フレームの経過時間から刻みの数を出すのは core の FrameClock に任せ、弾幕の形をフレームの速さで変えないようにする。
    public sealed class Game
    {
        private const float _tolerance = 1e-4f;

        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly SpawnSchedule<SpawnSpec> _spawns;
        private int _spawned;
        private double _quietSince = -1d;
        private float _shotCooldown;

        public Game(Content content)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            var spec = content.Spec;
            StepSeconds = spec.StepSeconds;
            Player = new Player(spec);
            EnemyBullets = new BulletPool(spec.EnemyBulletCapacity, spec.Area, StepSeconds);
            Shots = new BulletPool(spec.ShotCapacity, spec.Area, StepSeconds);
            FocusShots = new BulletPool(spec.ShotCapacity, spec.Area, StepSeconds);
            Enemies = new ReadOnlyCollection<Enemy>(_enemies);
            _spawns = new SpawnSchedule<SpawnSpec>(content.Stage.Spawns, spawn => spawn.At);
        }

        public event Action<string> Logged;

        public event Action<Player> PlayerHit;

        public event Action<Player> Bombed;

        public event Action<Enemy> EnemyAppeared;

        public event Action<Enemy> EnemyKilled;

        public event Action<Enemy> PhaseChanged;

        public event Action<Outcome> Ended;

        public Content Content { get; }

        public Spec Spec => Content.Spec;

        public float StepSeconds { get; }

        public Player Player { get; }

        public IReadOnlyList<Enemy> Enemies { get; }

        public Enemy Boss { get; private set; }

        public BulletPool EnemyBullets { get; }

        // 自機の弾は形ごとに分けて持つ。弾の配列は弾ごとの威力を持たないので、当たった数に形の威力を掛けるため。
        public BulletPool Shots { get; }

        public BulletPool FocusShots { get; }

        public long Score { get; private set; }

        public int Grazes { get; private set; }

        public int Steps { get; private set; }

        public double ElapsedSeconds => Steps * (double)StepSeconds;

        public Outcome Outcome { get; private set; }

        public bool IsOver => Outcome != Outcome.None;

        internal float ShotCooldown => _shotCooldown;

        public void Step(InputFrame input)
        {
            if (IsOver)
            {
                return;
            }

            Steps++;
            Player.Tick(StepSeconds);
            Player.Move(input, StepSeconds);
            if (input.Bomb)
            {
                TryBomb();
            }

            Shoot(input);
            SpawnDue();
            StepEnemies();
            if (IsOver)
            {
                return;
            }

            EnemyBullets.Step();
            Shots.Step();
            FocusShots.Step();
            StrikeEnemies();
            if (IsOver)
            {
                return;
            }

            StrikePlayer();
        }

        private void TryBomb()
        {
            if (Player.Bombs == 0 || Player.IsBombing)
            {
                return;
            }

            Player.Bombs--;
            Player.BombSeconds = Spec.BombSeconds;
            EnemyBullets.Clear();
            Emit(Log.Bombed(Player.Bombs));
            Bombed?.Invoke(Player);
        }

        private void Shoot(InputFrame input)
        {
            _shotCooldown = Math.Max(0f, _shotCooldown - StepSeconds);
            if (!input.Shot || _shotCooldown > _tolerance)
            {
                return;
            }

            var shot = Player.Focused ? Spec.FocusShot : Spec.Shot;
            var pool = Player.Focused ? FocusShots : Shots;
            for (var i = 0; i < shot.Count; i++)
            {
                pool.Spawn(Player.Position + new Vector2(shot.OffsetOf(i), 0f), shot.HeadingOf(i), shot.Speed, 0f, 0f, shot.Radius, shot.VisualId);
            }

            _shotCooldown += shot.Interval;
        }

        private void SpawnDue()
        {
            var stage = Content.Stage;
            while (_spawns.TryNext(ElapsedSeconds + _tolerance, out var spawn))
            {
                Appear(spawn, false);
            }

            if (Boss != null || !_spawns.Finished || _enemies.Count > 0)
            {
                return;
            }

            if (_quietSince < 0d)
            {
                _quietSince = ElapsedSeconds;
            }

            if (ElapsedSeconds - _quietSince + _tolerance >= stage.Boss.At)
            {
                Boss = Appear(stage.Boss, true);
                Emit(Log.BossAppeared(Boss.Spec.Id));
            }
        }

        private Enemy Appear(SpawnSpec spawn, bool isBoss)
        {
            var enemy = new Enemy(_spawned, Content.Enemies.Find(spawn.EnemyId), spawn, isBoss, Content.Patterns);
            _spawned++;
            _enemies.Add(enemy);
            EnemyAppeared?.Invoke(enemy);
            return enemy;
        }

        private void StepEnemies()
        {
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                enemy.Move(StepSeconds);

                // 道中の敵は道筋を終えたら去る。ボスは最後の点に留まって撃ち続ける。
                if (!enemy.IsBoss && enemy.AtPathEnd)
                {
                    _enemies.RemoveAt(i);
                    i--;
                    continue;
                }

                enemy.Tick(StepSeconds);
                if (enemy.PhaseTimedOut)
                {
                    if (!NextPhase(enemy, true))
                    {
                        if (IsOver)
                        {
                            return;
                        }

                        i--;
                        continue;
                    }
                }

                enemy.Fire(Player.Position, EnemyBullets, StepSeconds);
            }
        }

        private void StrikeEnemies()
        {
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                var radius = enemy.Spec.Radius;
                var damage = (Shots.Collide(enemy.Position, radius, radius).Hits * Spec.Shot.Damage)
                    + (FocusShots.Collide(enemy.Position, radius, radius).Hits * Spec.FocusShot.Damage);
                if (damage == 0)
                {
                    continue;
                }

                enemy.Struck();
                enemy.Health.TakeDamage(damage);
                if (!enemy.Health.IsDead)
                {
                    continue;
                }

                if (!NextPhase(enemy, false))
                {
                    if (IsOver)
                    {
                        return;
                    }

                    i--;
                }
            }
        }

        // 次の段へ移れたら true を、敵が消えたら false を返す。最後の段を削り切れば倒れ、最後の段の時間が切れれば去る。
        private bool NextPhase(Enemy enemy, bool timedOut)
        {
            if (!enemy.IsLastPhase)
            {
                enemy.EnterPhase(enemy.Phase + 1);
                if (Spec.PhaseClearsBullets)
                {
                    EnemyBullets.Clear();
                }

                Emit(Log.PhaseChanged(enemy.Spec.Id, enemy.Phase, enemy.Spec.Phases.Count, timedOut));
                PhaseChanged?.Invoke(enemy);
                return true;
            }

            _enemies.Remove(enemy);
            if (timedOut)
            {
                // 時間切れで去ったボスは倒していないので勝ちにしない。勝ち負けが決まらないまま遊べなくなるのを避け、負けで終える。
                if (enemy.IsBoss)
                {
                    Emit(Log.BossEscaped(enemy.Spec.Id));
                    End(Outcome.Lost);
                }

                return false;
            }

            Score += enemy.Spec.Score;
            Emit(Log.EnemyKilled(enemy.Spec.Id, enemy.Spec.Score));
            EnemyKilled?.Invoke(enemy);
            if (enemy.IsBoss)
            {
                End(Outcome.Won);
            }

            return false;
        }

        private void StrikePlayer()
        {
            if (Player.IsInvincible)
            {
                return;
            }

            var contact = EnemyBullets.Collide(Player.Position, Spec.HitRadius, Spec.GrazeRadius);
            if (contact.Grazes > 0)
            {
                Grazes += contact.Grazes;
                Score += (long)contact.Grazes * Spec.GrazeScore;
            }

            if (contact.Hit || TouchesEnemy())
            {
                Hit();
            }
        }

        private bool TouchesEnemy()
        {
            foreach (var enemy in _enemies)
            {
                var reach = enemy.Spec.Radius + Spec.HitRadius;
                if (Vector2.DistanceSquared(enemy.Position, Player.Position) < reach * reach)
                {
                    return true;
                }
            }

            return false;
        }

        private void Hit()
        {
            Player.Lives--;
            Emit(Log.PlayerHit(Player.Lives));
            PlayerHit?.Invoke(Player);
            if (Player.Lives == 0)
            {
                End(Outcome.Lost);
                return;
            }

            Player.Position = Spec.PlayerStart;
            Player.Bombs = Spec.Bombs;
            Player.BombSeconds = 0f;
            Player.HitInvulnerability.Start(Spec.HitInvincibleSeconds);
        }

        private void End(Outcome outcome)
        {
            Outcome = outcome;
            Emit(Log.Ended(outcome, ElapsedSeconds, Score));
            Ended?.Invoke(outcome);
        }

        private void Emit(string line)
        {
            Logged?.Invoke(line);
        }
    }
}
