using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Minimal
{
    // 進行を Unity に依存させないのは、EditMode のテストと専用サーバーで同じ規則を機器も物理も無しに進めるため。
    public sealed class MinimalGame
    {
        public const int PlayerId = 1;

        public const int FloorColliderId = 0;

        public const int ScorePerTarget = 1;

        public static readonly Side PlayerSide = Side.Alpha;

        private static readonly Vector3 _initialFacing = new Vector3(0f, 0f, 1f);

        private readonly BvhWorldCollision _world;
        private readonly CapsuleMover _mover;
        private readonly ModeSession _session;
        private readonly MinimalTarget[] _targets;
        private readonly List<StatModifier> _expiredModifiers = new List<StatModifier>();
        private float _verticalSpeed;
        private MinimalOutcome _finishReason;

        public MinimalGame(MinimalSpec spec)
            : this(spec, null)
        {
        }

        public MinimalGame(MinimalSpec spec, FactionTable factions)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Factions = factions ?? MinimalFactions.Default;
            var hostile = HostileFlags(spec, Factions);

            var colliders = new List<WorldCollider>
            {
                WorldCollider.Box(FloorColliderId, 0, WorldCollider.StaticGroup, spec.FloorCenter, spec.FloorHalfExtents, Quaternion.Identity),
            };
            _targets = new MinimalTarget[spec.TargetPositions.Count];
            for (var i = 0; i < _targets.Length; i++)
            {
                var id = TargetColliderId(i);
                var center = spec.TargetCenter(i);
                colliders.Add(WorldCollider.Box(id, 0, id, center, spec.TargetHalfExtents, Quaternion.Identity));
                _targets[i] = new MinimalTarget(i, id, center, spec.TargetMaxHealth, spec.TargetFactionIds[i], hostile[i]);
            }

            Targets = new ReadOnlyCollection<MinimalTarget>(_targets);
            _world = new BvhWorldCollision(new WorldMap(colliders));
            _mover = new CapsuleMover(_world, spec.Mover, spec.PlayerRadius, spec.PlayerHeight, new Vector3(0f, spec.PlayerHeight * 0.5f, 0f));
            _mover.Place(spec.PlayerSpawn, CapsuleContacts.None);
            Facing = _initialFacing;

            Health = new Health(spec.PlayerMaxHealth);
            var trophy = new ItemSpec(spec.TrophyItemId, spec.TrophyNameKey, maxStack: spec.TrophyMaxStack);
            Inventory = new Inventory(new ItemCatalog(new[] { trophy }, InventoryRule.Default));
            AttackCooldown = new CooldownCharges(spec.AttackCooldown);
            Stats = new StatSheet(spec.Stats);
            foreach (var modifier in spec.PlayerModifiers)
            {
                Stats.Apply(modifier);
            }

            _session = new ModeSession(
                new SoloLayout(PlayerSide),
                spec.TimeLimitSeconds,
                Array.Empty<IScoreRule>(),
                null,
                new IWinCondition[] { new ScoreLimitWin(spec.TargetsToWin * (double)ScorePerTarget) });
            _session.Join(PlayerId);
            _session.Ended += OnSessionEnded;
        }

        public event Action Attacked;

        public event Action<MinimalTarget> TargetHit;

        // 敵でない的を素通りさせず攻撃をそこで止めるのは、味方を盾にした奥の敵に当たらないようにするため。
        public event Action<MinimalTarget> TargetSpared;

        public event Action<MinimalTarget> TargetBroken;

        public event Action PlayerFell;

        public event Action<MinimalOutcome> Ended;

        public MinimalSpec Spec { get; }

        public IWorldCollision World => _world;

        public Health Health { get; }

        public Inventory Inventory { get; }

        public IReadOnlyList<MinimalTarget> Targets { get; }

        public FactionTable Factions { get; }

        public CooldownCharges AttackCooldown { get; }

        public StatSheet Stats { get; }

        public float MoveSpeed => Stats.Value(MinimalStats.MoveSpeedId);

        public float JumpSpeed => Stats.Value(MinimalStats.JumpSpeedId);

        public GameModeState State => _session.State;

        public MinimalOutcome Outcome { get; private set; }

        public Vector3 PlayerPosition => _mover.Position;

        public bool IsGrounded => _mover.IsGrounded;

        public Vector3 Facing { get; private set; }

        public int BrokenCount => (int)Math.Round(_session.GetScore(PlayerSide) / ScorePerTarget);

        public float RemainingSeconds => _session.RemainingSeconds;

        public double ElapsedSeconds => _session.ElapsedSeconds;

        public int TrophyCount => Inventory.CountOf(Spec.TrophyItemId);

        public static int TargetColliderId(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must not be negative");
            }

            return index + 1;
        }

        // 陣営の誤りは的に当てるまで分からないと直しにくいので、表に無い陣営と勝てない並びはここで断る。
        public static bool[] HostileFlags(MinimalSpec spec, FactionTable factions)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (factions == null)
            {
                throw new ArgumentNullException(nameof(factions));
            }

            if (!factions.Contains(spec.PlayerFactionId))
            {
                throw new ArgumentException("the player faction '" + spec.PlayerFactionId + "' is not in the factions", nameof(factions));
            }

            var hostile = new bool[spec.TargetFactionIds.Count];
            var hostileCount = 0;
            for (var i = 0; i < hostile.Length; i++)
            {
                var id = spec.TargetFactionIds[i];
                if (!factions.Contains(id))
                {
                    throw new ArgumentException("the faction '" + id + "' of target " + i + " is not in the factions", nameof(factions));
                }

                hostile[i] = factions.IsHostile(spec.PlayerFactionId, id);
                if (hostile[i])
                {
                    hostileCount++;
                }
            }

            if (hostileCount < spec.TargetsToWin)
            {
                throw new ArgumentException(
                    "only " + hostileCount + " targets are hostile to '" + spec.PlayerFactionId + "', fewer than targetsToWin (" + spec.TargetsToWin + ")",
                    nameof(factions));
            }

            return hostile;
        }

        public void Start()
        {
            _session.Start();
        }

        public void Step(MinimalInput input, float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (State != GameModeState.Playing)
            {
                return;
            }

            _expiredModifiers.Clear();
            Stats.Tick(deltaSeconds, _expiredModifiers);
            Move(input, deltaSeconds);
            if (State != GameModeState.Playing)
            {
                return;
            }

            AttackCooldown.Tick(deltaSeconds);
            if (input.Attack && AttackCooldown.TryUse() == CooldownBlock.None)
            {
                Attacked?.Invoke();
                Attack();
                if (State != GameModeState.Playing)
                {
                    return;
                }
            }

            _session.Tick(deltaSeconds);
        }

        private void Move(MinimalInput input, float deltaSeconds)
        {
            var move = input.Move;
            if (move.LengthSquared() > 0f)
            {
                Facing = Vector3.Normalize(new Vector3(move.X, 0f, move.Y));
            }

            if (_mover.IsGrounded && input.Jump)
            {
                _verticalSpeed = JumpSpeed;
            }

            // 立っている間も重力の分だけ下へ動かすのは、CapsuleMover が下へ動かしたときだけ足元の床を見つけるため。
            _verticalSpeed -= Spec.Gravity * deltaSeconds;
            var horizontal = new Vector3(move.X, 0f, move.Y) * (MoveSpeed * deltaSeconds);
            var contacts = _mover.Move(new Vector3(horizontal.X, _verticalSpeed * deltaSeconds, horizontal.Z));
            if ((contacts & CapsuleContacts.Below) != 0 && _verticalSpeed < 0f)
            {
                _verticalSpeed = 0f;
            }

            if ((contacts & CapsuleContacts.Above) != 0 && _verticalSpeed > 0f)
            {
                _verticalSpeed = 0f;
            }

            if (_mover.Position.Y < Spec.KillHeight)
            {
                Fall();
            }
        }

        private void Fall()
        {
            Health.TakeDamage(Spec.FallDamage);
            if (Health.IsDead)
            {
                _session.ReportDeath(PlayerId);
                _finishReason = MinimalOutcome.Died;
                _session.Finish(null);
                return;
            }

            _mover.Place(Spec.PlayerSpawn, CapsuleContacts.None);
            _verticalSpeed = 0f;
            Facing = _initialFacing;
            PlayerFell?.Invoke();
        }

        private void Attack()
        {
            var origin = _mover.Position + _mover.Center;
            if (!_world.Raycast(origin, Facing, Spec.AttackRange + Spec.PlayerRadius, Spec.Mover.LayerMask, out var hit))
            {
                return;
            }

            var target = FindTarget(hit.ColliderId);
            if (target == null || target.IsBroken)
            {
                return;
            }

            if (!target.IsHostile)
            {
                TargetSpared?.Invoke(target);
                return;
            }

            target.Health.TakeDamage(Spec.AttackDamage);
            TargetHit?.Invoke(target);
            if (!target.IsBroken)
            {
                return;
            }

            _world.SetGroupEnabled(target.ColliderId, false);
            Inventory.Add(Spec.TrophyItemId, 1);
            TargetBroken?.Invoke(target);

            // 得点の上限に届くとこの中で勝ちが決まり Ended が呼ばれるので、的の知らせを先に出しておく。
            _session.AddScore(PlayerSide, ScorePerTarget);
        }

        private MinimalTarget FindTarget(int colliderId)
        {
            foreach (var target in _targets)
            {
                if (target.ColliderId == colliderId)
                {
                    return target;
                }
            }

            return null;
        }

        private void OnSessionEnded(Side? winner)
        {
            Outcome = winner == PlayerSide
                ? MinimalOutcome.Won
                : _finishReason != MinimalOutcome.None ? _finishReason : MinimalOutcome.TimeUp;
            Ended?.Invoke(Outcome);
        }
    }
}
