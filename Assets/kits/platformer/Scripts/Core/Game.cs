using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Platformer.Core
{
    // 部屋をつないだマップを進む遊びの進行。Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を機器無しで進めるため。
    // 出来事は [Platformer] のログ行とイベントで知らせ、画面に出す文は持たない。
    public sealed class Game
    {
        public const string DefaultSaveSlot = "platformer";

        public const string SpikeSourceId = "spike";

        // 部屋に入ったとき、端からこれだけ内側に置く。マスの大きさに対する割合。端ちょうどに置くと、同じ刻みで元の部屋へ戻されうる。
        private const float _arrivalInsetFraction = 0.05f;

        // 敵が歩く先の足場を見るときに、さらに先へ足す長さ。マスの大きさに対する割合。
        private const float _probeFraction = 0.01f;

        // 敵ごとに木の種を変える掛け数。同じ木の敵が待ちの揺らぎまでそろって動かないようにする。
        private const int _seedStride = 7919;

        private readonly ISaveStorage _storage;
        private readonly string _slot;
        private readonly Action<string> _log;
        private readonly int _seed;
        private readonly FixedStep _clock;
        private readonly HashSet<string> _taken = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly HashSet<int> _struck = new HashSet<int>();
        private string _memorySave;
        private string _touchingSave;
        private bool _carriedAttack;
        private float _attackLeft;
        private float _attackCooldown;
        private float _invulnerable;

        // Continue のたびに増やす。イベントの受け手が Continue を呼んで部屋を作り直したら、その刻みの残りを打ち切るのに使う。
        private int _generation;

        // storage が null なら、セーブはこの Game の中にだけ残す。log には [Platformer] の行が 1 行ずつ渡る。
        public Game(Content content, ISaveStorage storage = null, string saveSlot = DefaultSaveSlot, Action<string> log = null, int seed = 0)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            _storage = storage;
            _slot = ExitSpec.Required(saveSlot, nameof(saveSlot));
            _log = log;
            _seed = seed;
            _clock = new FixedStep(content.Spec.StepsPerSecond, content.Spec.MaxStepsPerFrame);
            Health = new Health(content.Spec.PlayerMaxHealth);
            Enemies = new ReadOnlyCollection<Enemy>(_enemies);
            Shots = new ReadOnlyCollection<Shot>(_shots);

            var map = content.Map;
            var start = map.Find(map.StartRoom);
            var feet = map.Start.Feet(map.TileSize);
            Player = new Player(content.Spec, new AbilitySet(), feet);
            Enter(start, feet, null, false);
        }

        public event Action<RoomSpec, string> RoomEntered;

        public event Action<AbilitySpec, PickupSpec> AbilityGained;

        public event Action<Progress> Saved;

        public event Action<int, string> PlayerHurt;

        public event Action PlayerAttacked;

        public event Action<Enemy, int> EnemyHurt;

        public event Action<Enemy> EnemyKilled;

        public event Action<Enemy> EnemyShot;

        public event Action<Outcome> Ended;

        public Content Content { get; }

        public Spec Spec => Content.Spec;

        public MapSpec Map => Content.Map;

        public RoomSpec Room { get; private set; }

        public TileGrid Grid { get; private set; }

        public Player Player { get; }

        // Continue で作り直すので、受け手は Continue の後に付け直す。
        public Health Health { get; private set; }

        public IReadOnlyList<Enemy> Enemies { get; }

        public IReadOnlyList<Shot> Shots { get; }

        public Outcome Outcome { get; private set; }

        public double ElapsedSeconds { get; private set; }

        // 最後に書けたセーブ。まだ無ければ null。
        public Progress LastSave { get; private set; }

        public bool IsInvulnerable => _invulnerable > 0f;

        public float InvulnerableSeconds => _invulnerable;

        public bool IsAttacking => _attackLeft > 0f;

        // 振っている間の近接攻撃の当たり。振っていなければ null。
        public Aabb2? AttackBox
        {
            get
            {
                if (!IsAttacking)
                {
                    return null;
                }

                var body = Player.Body.Box;
                var left = Player.Facing > 0 ? body.Right : body.Left - Spec.AttackReach;
                return new Aabb2(left, body.Center.Y - (Spec.AttackHeight / 2f), Spec.AttackReach, Spec.AttackHeight);
            }
        }

        public bool IsTaken(string pickupId)
        {
            return pickupId != null && _taken.Contains(pickupId);
        }

        public float DistanceToPlayer(Enemy enemy)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            return Vector2.Distance(enemy.Body.Box.Center, Player.Body.Box.Center);
        }

        // 自機が右なら 1、左なら -1、真上か真下なら 0。
        public int DirectionToPlayer(Enemy enemy)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            var dx = Player.Body.Box.Center.X - enemy.Body.Box.Center.X;
            return Math.Abs(dx) < Grid.TileSize * _probeFraction ? 0 : Math.Sign(dx);
        }

        // 1 フレームぶんの入力と、そのフレームの秒で進める。動きは Spec の固定の刻みでだけ進め、押し始めは最初の刻みにだけ渡す。
        public void Step(InputFrame input, float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (Outcome != Outcome.None)
            {
                return;
            }

            _carriedAttack |= input.Attack;
            var steps = _clock.Advance(deltaSeconds);
            if (steps == 0)
            {
                // 刻みが進まないフレームの押し始めは Player が次の刻みへ持ち越す。
                Player.Advance(input, Grid, 0);
                return;
            }

            var generation = _generation;
            for (var i = 0; i < steps && Outcome == Outcome.None && generation == _generation; i++)
            {
                var attack = i == 0 && _carriedAttack;
                if (i == 0)
                {
                    _carriedAttack = false;
                }

                StepOnce(i == 0 ? input : input.HeldOnly(), attack);
            }
        }

        // セーブした部屋のセーブ地点に、セーブした能力と取った取得物で戻る。セーブが無いか読めなければ始めから遊び直し、false を返す。
        public bool Continue()
        {
            var progress = ReadSave();
            _generation++;
            Outcome = Outcome.None;
            Health = new Health(Spec.PlayerMaxHealth);
            _invulnerable = 0f;
            _attackLeft = 0f;
            _attackCooldown = 0f;
            _carriedAttack = false;
            _clock.Reset();
            Player.Abilities.Clear();
            _taken.Clear();

            var tileSize = Map.TileSize;
            if (progress == null)
            {
                LastSave = null;
                var start = Map.Find(Map.StartRoom);
                Write(Log.StartedOver(start.Id));
                Enter(start, Map.Start.Feet(tileSize), null, false);
                return false;
            }

            foreach (var ability in progress.Abilities)
            {
                Player.Abilities.Add(ability);
            }

            foreach (var pickup in progress.Taken)
            {
                _taken.Add(pickup);
            }

            LastSave = progress;
            var room = Map.Find(progress.Room);
            var point = room.FindSavePoint(progress.SavePoint);
            Write(Log.Continued(room.Id, point.Id));
            Enter(room, point.At.Feet(tileSize), null, false);
            return true;
        }

        internal bool TryShoot(Enemy enemy)
        {
            if (enemy.IsDead || !enemy.ShotReady)
            {
                return false;
            }

            var from = enemy.Body.Box.Center;
            var offset = Player.Body.Box.Center - from;
            var length = offset.Length();
            if (!(length > Grid.TileSize * _probeFraction))
            {
                return false;
            }

            var direction = offset / length;
            if (direction.X != 0f)
            {
                enemy.Facing = direction.X > 0f ? 1 : -1;
            }

            _shots.Add(new Shot(enemy.Spec, from, direction * enemy.Spec.ShotSpeed));
            enemy.ShotCooldown = enemy.Spec.ShotCooldownSeconds;
            EnemyShot?.Invoke(enemy);
            return true;
        }

        private void StepOnce(InputFrame input, bool attack)
        {
            var dt = Spec.StepSeconds;
            var generation = _generation;
            ElapsedSeconds += dt;
            _invulnerable = Math.Max(_invulnerable - dt, 0f);
            _attackCooldown = Math.Max(_attackCooldown - dt, 0f);
            if (attack && _attackCooldown <= 0f)
            {
                _attackLeft = Spec.AttackSeconds;
                _attackCooldown = Spec.AttackCooldownSeconds;
                _struck.Clear();
                PlayerAttacked?.Invoke();
            }

            Player.Advance(input, Grid, 1);
            if (CrossEdge() || !Running(generation))
            {
                return;
            }

            if (Player.TouchedSpike)
            {
                Hurt(Spec.SpikeDamage, SpikeSourceId, -Player.Facing);
                if (!Running(generation))
                {
                    return;
                }
            }

            TakePickups();
            TouchSavePoints();
            if (!Running(generation))
            {
                return;
            }

            Strike(dt);
            if (!Running(generation))
            {
                return;
            }

            for (var i = 0; i < _enemies.Count; i++)
            {
                StepEnemy(_enemies[i], dt);
                if (!Running(generation))
                {
                    return;
                }
            }

            StepShots(dt);
        }

        private bool Running(int generation)
        {
            return Outcome == Outcome.None && generation == _generation;
        }

        // 体の真ん中が部屋の端を越えたら、その端の出口につながった部屋へ移す。移したか負けたら true。
        private bool CrossEdge()
        {
            var center = Player.Body.Box.Center;
            ExitSide side;
            if (center.X < 0f)
            {
                side = ExitSide.Left;
            }
            else if (center.X >= Grid.Width)
            {
                side = ExitSide.Right;
            }
            else if (center.Y >= Grid.Height)
            {
                side = ExitSide.Up;
            }
            else if (center.Y < 0f)
            {
                side = ExitSide.Down;
            }
            else
            {
                return false;
            }

            var tileSize = Map.TileSize;
            var along = (side == ExitSide.Left || side == ExitSide.Right ? center.Y : center.X) / tileSize;
            var exit = Room.ExitAt(side, along);
            if (exit == null)
            {
                if (side == ExitSide.Down)
                {
                    Write(Log.Fell(Room.Id));
                    Health.TakeDamage(Health.Current);
                    End(Outcome.Lost);
                    return true;
                }

                // RoomSpec が出口の他の左右と上の端を閉じさせるので来ないはずだが、来たら端の内側へ戻して部屋の外に取り残さない。
                var feet = Player.Body.Feet;
                var halfWidth = Spec.BodyWidth / 2f;
                Player.Place(new Vector2(
                    Clamp(feet.X, halfWidth, Grid.Width - halfWidth),
                    Clamp(feet.Y, 0f, Grid.Height - Spec.BodyHeight)));
                return false;
            }

            var target = Map.Find(exit.To);
            var arrival = target.FindExit(exit.ToExit);
            Enter(target, ArrivalFeet(target, arrival, along - exit.Start), arrival.Id, true);
            return true;
        }

        // 出た出口の中での位置 (offset、マスの単位) を、入る出口の中でも保つ。高い所から出たら高い所に出るようにするため。
        private Vector2 ArrivalFeet(RoomSpec room, ExitSpec exit, float offset)
        {
            var tileSize = Map.TileSize;
            var width = Spec.BodyWidth;
            var height = Spec.BodyHeight;
            var inset = tileSize * _arrivalInsetFraction;
            var low = exit.Start * tileSize;
            var high = exit.End * tileSize;
            var along = (exit.Start + offset) * tileSize;
            switch (exit.Side)
            {
                case ExitSide.Left:
                    return new Vector2((width / 2f) + inset, Clamp(along - (height / 2f), low, high - height));
                case ExitSide.Right:
                    return new Vector2((room.Columns * tileSize) - (width / 2f) - inset, Clamp(along - (height / 2f), low, high - height));
                case ExitSide.Down:
                    return new Vector2(Clamp(along, low + (width / 2f), high - (width / 2f)), inset);
                default:
                    return new Vector2(Clamp(along, low + (width / 2f), high - (width / 2f)), (room.Rows * tileSize) - height - inset);
            }
        }

        private void Enter(RoomSpec room, Vector2 feet, string exitId, bool keepMomentum)
        {
            Room = room;
            Grid = room.CreateGrid(Map.TileSize);
            _enemies.Clear();
            _shots.Clear();
            _struck.Clear();
            _attackLeft = 0f;
            if (keepMomentum)
            {
                Player.Transfer(feet);
            }
            else
            {
                Player.Place(feet);
            }

            var tileSize = Map.TileSize;
            for (var i = 0; i < room.Enemies.Count; i++)
            {
                var placed = room.Enemies[i];
                var kind = Content.Enemies.Find(placed.Kind);
                var enemy = new Enemy(i, kind, placed.At.Feet(tileSize));
                enemy.Facing = feet.X < enemy.Spawn.X ? -1 : 1;
                enemy.Brain = new BehaviorTree(Content.BehaviorOf(kind), Brain.Handlers(this, enemy), unchecked(_seed + (i * _seedStride)));
                _enemies.Add(enemy);
            }

            // 入ったときに乗っていたセーブ地点では、一度離れるまでセーブしない。セーブから戻った直後に同じセーブを書き直さないため。
            _touchingSave = SavePointUnderPlayer()?.Id;
            Write(Log.RoomEntered(room.Id, exitId));
            RoomEntered?.Invoke(room, exitId);
            if (string.Equals(room.Id, Map.Goal, StringComparison.Ordinal))
            {
                End(Outcome.Won);
            }
        }

        private void TakePickups()
        {
            var body = Player.Body.Box;
            var tileSize = Map.TileSize;
            foreach (var pickup in Room.Pickups)
            {
                if (_taken.Contains(pickup.Id) || !body.Overlaps(pickup.At.Cell(tileSize)))
                {
                    continue;
                }

                _taken.Add(pickup.Id);

                // 持っている能力をもう一度拾っても、新しく手に入れたとは知らせない。
                if (Player.Abilities.Add(pickup.Ability))
                {
                    Write(Log.AbilityGained(pickup.Ability, pickup.Id));
                    AbilityGained?.Invoke(Content.Abilities.Find(pickup.Ability), pickup);
                }
            }
        }

        private void TouchSavePoints()
        {
            var point = SavePointUnderPlayer();
            var id = point?.Id;
            if (point != null && !string.Equals(id, _touchingSave, StringComparison.Ordinal))
            {
                Save(point);
            }

            _touchingSave = id;
        }

        private SavePointSpec SavePointUnderPlayer()
        {
            var body = Player.Body.Box;
            foreach (var point in Room.SavePoints)
            {
                if (body.Overlaps(point.At.Cell(Map.TileSize)))
                {
                    return point;
                }
            }

            return null;
        }

        private void Save(SavePointSpec point)
        {
            var progress = new Progress(Room.Id, point.Id, Player.Abilities.Ids, _taken);
            var text = ProgressJson.Write(progress);
            if (_storage == null)
            {
                _memorySave = text;
            }
            else
            {
                // 書けなくても遊びは止めない。負けたときは前に書けたセーブへ戻る。
                try
                {
                    _storage.Write(_slot, text);
                }
                catch (IOException e)
                {
                    Write(Log.SaveFailed(e.Message));
                    return;
                }
                catch (UnauthorizedAccessException e)
                {
                    Write(Log.SaveFailed(e.Message));
                    return;
                }
            }

            LastSave = progress;
            Write(Log.Saved(progress.Room, progress.SavePoint));
            Saved?.Invoke(progress);
        }

        private Progress ReadSave()
        {
            string text;
            if (_storage == null)
            {
                text = _memorySave;
            }
            else
            {
                try
                {
                    if (!_storage.TryRead(_slot, out text))
                    {
                        text = null;
                    }
                }
                catch (IOException e)
                {
                    Write(Log.SaveRejected("the save '" + _slot + "' could not be read: " + e.Message));
                    return null;
                }
                catch (UnauthorizedAccessException e)
                {
                    Write(Log.SaveRejected("the save '" + _slot + "' could not be read: " + e.Message));
                    return null;
                }
            }

            if (text == null)
            {
                return null;
            }

            try
            {
                return ProgressJson.Read(text, _slot, Content);
            }
            catch (FormatException e)
            {
                Write(Log.SaveRejected(e.Message));
                return null;
            }
        }

        private void Strike(float dt)
        {
            var hit = AttackBox;
            if (hit == null)
            {
                return;
            }

            var generation = _generation;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead || _struck.Contains(enemy.Index) || !hit.Value.Overlaps(enemy.Body.Box))
                {
                    continue;
                }

                // 1 回の振りで同じ敵に当てるのは 1 度だけ。当たりが残る間、刻みごとに削らないようにする。
                _struck.Add(enemy.Index);
                enemy.Health.TakeDamage(Spec.AttackDamage);
                EnemyHurt?.Invoke(enemy, Spec.AttackDamage);
                if (enemy.IsDead)
                {
                    enemy.Brain.Reset();
                    enemy.Halt();
                    EnemyKilled?.Invoke(enemy);
                }

                if (!Running(generation))
                {
                    return;
                }
            }

            _attackLeft = Math.Max(_attackLeft - dt, 0f);
        }

        private void StepEnemy(Enemy enemy, float dt)
        {
            if (enemy.IsDead)
            {
                return;
            }

            enemy.ShotCooldown = Math.Max(enemy.ShotCooldown - dt, 0f);
            enemy.Brain.Advance(dt);

            var vx = enemy.Facing * enemy.Speed;
            if (vx != 0f && enemy.Body.Touches(BoxContacts.Below) && !GroundAhead(enemy, vx * dt))
            {
                if (enemy.Patrolling)
                {
                    enemy.Facing = -enemy.Facing;
                }

                vx = 0f;
            }

            var vy = enemy.Body.Velocity.Y;
            var next = Math.Max(vy - (Spec.Gravity * dt), -Spec.MaxFallSpeed);

            // Player と同じく、刻みの始めと終わりの速さの平均で落とす。
            var dy = (vy + next) / 2f * dt;
            enemy.Body.Velocity = new Vector2(vx, next);
            enemy.Body.Move(Grid, vx * dt, dy);
            if (enemy.Patrolling && vx != 0f && enemy.Body.Touches(vx > 0f ? BoxContacts.Right : BoxContacts.Left))
            {
                enemy.Facing = -enemy.Facing;
            }

            // 底無しの穴に落ちた敵は、倒したとは知らせずに消す。
            if (enemy.Body.Box.Top < 0f)
            {
                enemy.Health.TakeDamage(enemy.Health.Current);
                enemy.Brain.Reset();
                enemy.Halt();
                return;
            }

            if (enemy.Spec.ContactDamage > 0 && Player.Body.Box.Overlaps(enemy.Body.Box))
            {
                Hurt(enemy.Spec.ContactDamage, enemy.Spec.Id, AwayFrom(enemy.Body.Box.Center.X));
            }
        }

        private bool GroundAhead(Enemy enemy, float dx)
        {
            var box = enemy.Body.Box;
            var probe = Grid.TileSize * _probeFraction;
            var x = dx > 0f ? box.Right + dx + probe : box.Left + dx - probe;
            return Grid[Grid.IndexOf(x), Grid.IndexOf(box.Bottom - probe)] != Tile.Empty;
        }

        private void StepShots(float dt)
        {
            for (var i = _shots.Count - 1; i >= 0; i--)
            {
                var shot = _shots[i];
                var step = shot.Velocity * dt;
                shot.Center += step;
                shot.Remaining -= step.Length();
                if (shot.Remaining <= 0f || Blocks(shot.Center))
                {
                    _shots.RemoveAt(i);
                    continue;
                }

                if (shot.Box.Overlaps(Player.Body.Box))
                {
                    _shots.RemoveAt(i);
                    Hurt(shot.From.ShotDamage, shot.From.Id, shot.Velocity.X >= 0f ? 1 : -1);

                    // 被弾の受け手が Continue を呼ぶと弾の一覧が作り直されるので、この刻みの残りの弾は次の刻みで動かす。
                    return;
                }
            }
        }

        // 弾は固い床ととげで止まり、すり抜け床は抜ける。部屋の外へ出ても消す。
        private bool Blocks(Vector2 point)
        {
            if (point.X < 0f || point.Y < 0f || point.X >= Grid.Width || point.Y >= Grid.Height)
            {
                return true;
            }

            var tile = Grid[Grid.IndexOf(point.X), Grid.IndexOf(point.Y)];
            return tile == Tile.Solid || tile == Tile.Spike;
        }

        private int AwayFrom(float x)
        {
            return Player.Body.Box.Center.X >= x ? 1 : -1;
        }

        private void Hurt(int damage, string sourceId, int away)
        {
            if (damage <= 0 || _invulnerable > 0f || Outcome != Outcome.None)
            {
                return;
            }

            Health.TakeDamage(damage);
            _invulnerable = Spec.InvulnerableSeconds;
            Player.Knock(new Vector2(away * Spec.KnockbackSpeed, Spec.KnockbackVerticalSpeed), Spec.KnockbackSeconds);
            Write(Log.Hurt(sourceId, damage, Health.Current));
            PlayerHurt?.Invoke(damage, sourceId);
            if (Health.IsDead && Outcome == Outcome.None)
            {
                End(Outcome.Lost);
            }
        }

        private void End(Outcome outcome)
        {
            Outcome = outcome;
            Write(Log.Ended(outcome, ElapsedSeconds));
            Ended?.Invoke(outcome);
        }

        private void Write(string line)
        {
            _log?.Invoke(line);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
