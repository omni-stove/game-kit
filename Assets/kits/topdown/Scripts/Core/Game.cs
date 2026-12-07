using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    // 進行を Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を機器も物理も無しに進めるため。
    // 部屋を順に片付けると Spec.ScorePerRoom 点ずつ入り、部屋の数の分に届くと ModeSession が勝ちを決める。
    public sealed class Game
    {
        // CapsuleMover は床の少し上から下へ動かしたときに床を見つけるので、生まれる位置を床からわずかに浮かせる。
        public const float SpawnLift = 0.05f;

        public static readonly Side PlayerSide = Side.Alpha;

        private readonly BvhWorldCollision _world;
        private readonly ModeSession _session;
        private readonly Enemy[] _enemies;
        private readonly bool[] _entered;
        private readonly bool[] _cleared;
        private readonly List<StatusEffectTick> _ticks = new List<StatusEffectTick>();
        private readonly List<string> _ended = new List<string>();
        private Outcome _finishReason;

        public Game(Content content, int seed = 0)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            var layout = content.Layout;
            Arena = new Arena(layout);
            _world = new BvhWorldCollision(Arena.Map);

            Player = new Player(content.Spec, content.Stamina, _world, Geometry.OnFloor(layout.PlayerSpawnWorld, SpawnLift));

            var enemies = new List<Enemy>();
            for (var room = 0; room < layout.Rooms.Count; room++)
            {
                foreach (var placed in layout.Rooms[room].Enemies)
                {
                    var kind = content.Enemies.Find(placed.Kind);
                    var spawn = Geometry.OnFloor(layout.ToWorld(room, placed.Position), SpawnLift);
                    var enemy = new Enemy(enemies.Count, room, kind, _world, content.Spec.Mover, spawn);

                    // 敵ごとに種を変えるのは、同じ木の敵が待ちの揺らぎ (randomSeconds) までそろって動かないようにするため。
                    enemy.Brain = new BehaviorTree(content.BehaviorOf(kind), Brain.Handlers(this, enemy), unchecked(seed + (enemy.ActorId * 7919)));
                    enemies.Add(enemy);
                }
            }

            _enemies = enemies.ToArray();
            Enemies = new ReadOnlyCollection<Enemy>(_enemies);
            _entered = new bool[layout.Rooms.Count];
            _cleared = new bool[layout.Rooms.Count];
            CurrentRoom = -1;

            _session = new ModeSession(
                new SoloLayout(PlayerSide),
                content.Spec.TimeLimitSeconds,
                Array.Empty<IScoreRule>(),
                null,
                new IWinCondition[] { new ScoreLimitWin(layout.Rooms.Count * (double)content.Spec.ScorePerRoom) });
            _session.Join(Player.ActorId);
            _session.Ended += OnSessionEnded;
        }

        public event Action PlayerAttacked;

        public event Action PlayerDodged;

        public event Action<int> PlayerHurt;

        public event Action<Enemy> EnemyAttacked;

        public event Action<Enemy, int> EnemyHurt;

        public event Action<Enemy> EnemyKilled;

        public event Action<int> RoomEntered;

        public event Action<int> RoomCleared;

        public event Action<int> DoorOpened;

        public event Action<Outcome> Ended;

        public Content Content { get; }

        public Arena Arena { get; }

        public IWorldCollision World => _world;

        public Player Player { get; }

        public IReadOnlyList<Enemy> Enemies { get; }

        public GameModeState State => _session.State;

        public Outcome Outcome { get; private set; }

        // プレイヤーが今いる部屋。部屋の外 (壁の中など) なら直前の部屋のまま。
        public int CurrentRoom { get; private set; }

        public double Score => _session.GetScore(PlayerSide);

        public int ClearedRooms => (int)Math.Round(_session.GetScore(PlayerSide) / Content.Spec.ScorePerRoom);

        public float RemainingSeconds => _session.RemainingSeconds;

        public double ElapsedSeconds => _session.ElapsedSeconds;

        public bool IsRoomCleared(int room) => _cleared[CheckRoom(room)];

        public bool IsDoorOpen(int door)
        {
            if (door < 0 || door >= Arena.Doors.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(door), door, "no door with this index");
            }

            return !_world.IsGroupEnabled(Arena.DoorGroup(door));
        }

        public int AliveIn(int room)
        {
            CheckRoom(room);
            var count = 0;
            foreach (var enemy in _enemies)
            {
                if (enemy.RoomIndex == room && !enemy.IsDead)
                {
                    count++;
                }
            }

            return count;
        }

        public float DistanceToPlayer(Enemy enemy)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            return WorldGeometry.HorizontalDistance(enemy.Position, Player.Position);
        }

        public void Start()
        {
            _session.Start();
            UpdateRoom();
        }

        public void Step(InputFrame input, float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (State != GameModeState.Playing)
            {
                return;
            }

            StepPlayer(input, deltaSeconds);
            if (State != GameModeState.Playing)
            {
                return;
            }

            UpdateRoom();
            if (State != GameModeState.Playing)
            {
                return;
            }

            foreach (var enemy in _enemies)
            {
                StepEnemy(enemy, deltaSeconds);
                if (State != GameModeState.Playing)
                {
                    return;
                }
            }

            foreach (var enemy in _enemies)
            {
                Separate(enemy);
            }

            _session.Tick(deltaSeconds);
        }

        internal bool TryBeginEnemyAttack(Enemy enemy)
        {
            if (enemy.IsDead || enemy.IsDashing || !enemy.Attack.TryStart())
            {
                return false;
            }

            // 振り始めで向きを決めて溜めの間は振り向かない。溜めの間に回り込むか回避すれば外れるようにするため。
            if (WorldGeometry.TryHorizontalDirection(Player.Position - enemy.Position, out var facing))
            {
                enemy.Facing = facing;
            }

            enemy.Halt();
            EnemyAttacked?.Invoke(enemy);
            if (enemy.Attack.Phase == AbilityPhase.Active)
            {
                StrikePlayer(enemy);
            }

            return true;
        }

        private void StepPlayer(InputFrame input, float deltaSeconds)
        {
            var player = Player;
            player.Stamina.Tick(deltaSeconds, false);
            player.Dodge.Tick(deltaSeconds);
            var swing = player.Attack.Tick(deltaSeconds);
            if ((swing & AbilitySlotStep.EffectStarted) != 0)
            {
                StrikeEnemies();
                if (State != GameModeState.Playing)
                {
                    return;
                }
            }

            var move = new Vector3(input.Move.X, 0f, input.Move.Y);
            if (input.Dodge)
            {
                TryDodge(move);
            }

            if (input.Attack && !player.IsDodging)
            {
                TryAttack();
                if (State != GameModeState.Playing)
                {
                    return;
                }
            }

            Vector3 horizontal;
            // シューターの DodgeMotion は MotorSpec に結び付いていて使えず、core に決まった距離を決まった秒で進む回避が無いので、残り秒で進める。
            if (player.IsDodging)
            {
                var seconds = Math.Min(deltaSeconds, player.DodgeRemaining);
                player.DodgeRemaining -= seconds;
                horizontal = player.DodgeDirection * (player.Spec.DodgeSpeed * seconds);
                if (player.DodgeRemaining <= 0f)
                {
                    player.DodgeRemaining = 0f;
                    player.Dodge.End();
                }
            }
            else
            {
                var speed = player.Spec.MoveSpeed * (player.IsAttacking ? player.Spec.AttackMoveFactor : 1f);
                horizontal = move * (speed * deltaSeconds);

                // 溜めの間は振る向きを変えない。振り始めに狙った向きへ当てるため。
                if (!player.IsAttacking && WorldGeometry.TryHorizontalDirection(move, out var facing))
                {
                    player.Facing = facing;
                }
            }

            player.VerticalSpeed = Fall(player.Mover, player.VerticalSpeed, horizontal, deltaSeconds);

            TickStatusEffects(player.StatusEffects, deltaSeconds);
            foreach (var tick in _ticks)
            {
                HurtPlayer(tick.Damage);
                if (State != GameModeState.Playing)
                {
                    return;
                }
            }
        }

        private void TryDodge(Vector3 move)
        {
            var player = Player;
            if (player.IsDodging || !player.Dodge.CanStart || !player.Stamina.CanAfford(Uses.Dodge))
            {
                return;
            }

            if (!player.Stamina.TrySpend(Uses.Dodge) || !player.Dodge.TryStart())
            {
                return;
            }

            var direction = WorldGeometry.TryHorizontalDirection(move, out var toward) ? toward : player.Facing;

            // 回避は振りを打ち切る。溜めの最中に危ないと見て逃げられるようにするため。
            player.Attack.End();
            player.DodgeDirection = direction;
            player.DodgeRemaining = player.Spec.DodgeSeconds;
            player.Facing = direction;
            PlayerDodged?.Invoke();
        }

        private void TryAttack()
        {
            var player = Player;
            if (!player.Attack.CanStart || !player.Stamina.CanAfford(Uses.Attack))
            {
                return;
            }

            if (!player.Stamina.TrySpend(Uses.Attack) || !player.Attack.TryStart())
            {
                return;
            }

            PlayerAttacked?.Invoke();
            if (player.Attack.Phase == AbilityPhase.Active)
            {
                StrikeEnemies();
            }
        }

        private void StrikeEnemies()
        {
            var player = Player;
            var attack = player.Spec.Attack;
            player.Attack.End();
            foreach (var enemy in _enemies)
            {
                if (enemy.IsDead || !enemy.IsAwake
                    || !Melee.Reaches(player.Position, player.Facing, attack, enemy.Position, enemy.Radius))
                {
                    continue;
                }

                if (attack.StatusEffect != null)
                {
                    enemy.StatusEffects.Afflict(attack.StatusEffect, Player.ActorId, string.Empty);
                }

                HurtEnemy(enemy, attack.Damage);
                if (State != GameModeState.Playing)
                {
                    return;
                }
            }
        }

        private void StepEnemy(Enemy enemy, float deltaSeconds)
        {
            if (enemy.IsDead || !enemy.IsAwake)
            {
                return;
            }

            enemy.Brain.Advance(deltaSeconds);
            if (State != GameModeState.Playing)
            {
                return;
            }

            var swing = enemy.Attack.Tick(deltaSeconds);
            if ((swing & AbilitySlotStep.EffectStarted) != 0)
            {
                StrikePlayer(enemy);
                if (State != GameModeState.Playing)
                {
                    return;
                }
            }

            var direction = enemy.MoveDirection;
            var speed = enemy.MoveSpeed;
            var seconds = enemy.IsDashing ? enemy.AdvanceDash(deltaSeconds) : deltaSeconds;
            var horizontal = enemy.IsAttacking ? Vector3.Zero : direction * (speed * seconds);
            enemy.VerticalSpeed = Fall(enemy.Mover, enemy.VerticalSpeed, horizontal, deltaSeconds);
            if (!enemy.IsAttacking && WorldGeometry.TryHorizontalDirection(Player.Position - enemy.Position, out var facing))
            {
                enemy.Facing = facing;
            }

            TickStatusEffects(enemy.StatusEffects, deltaSeconds);
            foreach (var tick in _ticks)
            {
                HurtEnemy(enemy, tick.Damage);
                if (State != GameModeState.Playing || enemy.IsDead)
                {
                    return;
                }
            }
        }

        private void StrikePlayer(Enemy enemy)
        {
            var attack = enemy.Spec.Attack;
            enemy.Attack.End();
            if (Player.IsInvulnerable || !Melee.Reaches(enemy.Position, enemy.Facing, attack, Player.Position, Player.Radius))
            {
                return;
            }

            if (attack.StatusEffect != null)
            {
                Player.StatusEffects.Afflict(attack.StatusEffect, enemy.ActorId, enemy.Spec.Id);
            }

            HurtPlayer(attack.Damage);
        }

        private void HurtPlayer(int damage)
        {
            if (damage <= 0 || Player.IsInvulnerable || Player.Health.IsDead)
            {
                return;
            }

            Player.Health.TakeDamage(damage);
            PlayerHurt?.Invoke(damage);
            if (!Player.Health.IsDead)
            {
                return;
            }

            _finishReason = Outcome.Died;
            _session.ReportDeath(Player.ActorId);
            _session.Finish(null);
        }

        private void HurtEnemy(Enemy enemy, int damage)
        {
            if (damage <= 0 || enemy.IsDead)
            {
                return;
            }

            enemy.Health.TakeDamage(damage);
            EnemyHurt?.Invoke(enemy, damage);
            if (!enemy.IsDead)
            {
                return;
            }

            enemy.Brain.Reset();
            enemy.Attack.End();
            enemy.StopDash();
            enemy.Halt();
            enemy.StatusEffects.Clear();
            EnemyKilled?.Invoke(enemy);
            if (AliveIn(enemy.RoomIndex) == 0)
            {
                ClearRoom(enemy.RoomIndex);
            }
        }

        private void UpdateRoom()
        {
            var room = Arena.Layout.RoomAt(Player.Position.Z);
            if (room < 0 || room == CurrentRoom)
            {
                return;
            }

            CurrentRoom = room;
            if (_entered[room])
            {
                return;
            }

            _entered[room] = true;
            foreach (var enemy in _enemies)
            {
                if (enemy.RoomIndex == room && !enemy.IsDead)
                {
                    enemy.IsAwake = true;
                }
            }

            RoomEntered?.Invoke(room);
            if (AliveIn(room) == 0)
            {
                ClearRoom(room);
            }
        }

        private void ClearRoom(int room)
        {
            if (_cleared[room])
            {
                return;
            }

            _cleared[room] = true;
            if (room < Arena.Doors.Count)
            {
                _world.SetGroupEnabled(Arena.DoorGroup(room), false);
                DoorOpened?.Invoke(room);
            }

            RoomCleared?.Invoke(room);

            // 最後の部屋ならこの中で勝ちが決まり Ended が呼ばれるので、部屋と扉の知らせを先に出しておく。
            _session.AddScore(PlayerSide, Content.Spec.ScorePerRoom);
        }

        // 敵どうしと敵とプレイヤーは世界の当たりを持たないので、重なった分だけ敵を押し出す。押し出しも CapsuleMover で動かし、壁へめり込ませない。
        // プレイヤーは押さないのは、群がられても操作した通りに動けるようにするため。
        private void Separate(Enemy enemy)
        {
            if (enemy.IsDead || !enemy.IsAwake)
            {
                return;
            }

            var push = Apart(enemy.Position, Player.Position, enemy.Radius + Player.Radius);
            foreach (var other in _enemies)
            {
                if (other.Index == enemy.Index || other.IsDead || !other.IsAwake)
                {
                    continue;
                }

                // 互いに半分ずつ押し合い、2 体の間で押し出しが行き過ぎないようにする。
                push += Apart(enemy.Position, other.Position, enemy.Radius + other.Radius) * 0.5f;
            }

            if (push.LengthSquared() > 0f)
            {
                enemy.Mover.Move(push);
            }
        }

        private static Vector3 Apart(Vector3 position, Vector3 from, float minDistance)
        {
            var offset = WorldGeometry.Flat(position - from);
            var distance = offset.Length();
            if (!(distance < minDistance))
            {
                return Vector3.Zero;
            }

            // ちょうど重なったときは向きが決まらないので、手前 (-z) へ押す。毎回同じ向きにして結果を決まったものにするため。
            var direction = WorldGeometry.TryHorizontalDirection(offset, out var away) ? away : new Vector3(0f, 0f, -1f);
            return direction * (minDistance - distance);
        }

        // 立っている間も重力の分だけ下へ動かすのは、CapsuleMover が下へ動かしたときだけ足元の床を見つけるため。
        private float Fall(CapsuleMover mover, float verticalSpeed, Vector3 horizontal, float deltaSeconds)
        {
            verticalSpeed -= Content.Spec.Gravity * deltaSeconds;
            var contacts = mover.Move(new Vector3(horizontal.X, verticalSpeed * deltaSeconds, horizontal.Z));
            if ((contacts & CapsuleContacts.Below) != 0 && verticalSpeed < 0f)
            {
                verticalSpeed = 0f;
            }

            return verticalSpeed;
        }

        // core に StatusEffects の刻みを Health に当てる受け手が無いので、シューターの StatusEffectReceiver と同じことをここで持つ。
        private void TickStatusEffects(StatusEffects effects, float deltaSeconds)
        {
            _ticks.Clear();
            _ended.Clear();
            effects.Tick(deltaSeconds, _ticks, _ended);
        }

        private int CheckRoom(int room)
        {
            if (room < 0 || room >= _cleared.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(room), room, "no room with this index");
            }

            return room;
        }

        private void OnSessionEnded(Side? winner)
        {
            Outcome = winner == PlayerSide
                ? Outcome.Won
                : _finishReason != Outcome.None ? _finishReason : Outcome.TimeUp;
            Ended?.Invoke(Outcome);
        }
    }
}
