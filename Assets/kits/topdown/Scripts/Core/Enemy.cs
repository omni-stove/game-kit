using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    // ビヘイビアツリーは刻み (既定 10 回/秒) でしか回らないので、木は「どちらへどれだけの速さで動くか」を決めるだけにし、
    // 動かすのは毎フレームの Game.Step に任せる。フレームの長さで動きが変わらないようにするため。
    public sealed class Enemy
    {
        // 状態異常の刻みは hurt に渡すのは、倒れたときの片付けや部屋の片付けを Game の 1 か所に置くため。
        internal Enemy(int index, int roomIndex, EnemySpec spec, IWorldCollision world, CapsuleMoverSpec mover, Vector3 spawn, Action<Enemy, int> hurt)
        {
            if (hurt == null)
            {
                throw new ArgumentNullException(nameof(hurt));
            }

            Index = index;
            RoomIndex = roomIndex;
            Spec = spec;
            Spawn = spawn;
            Mover = new CapsuleMover(world, mover, spec.Radius, spec.Height, new Vector3(0f, spec.Height * 0.5f, 0f));
            Mover.Place(spawn, CapsuleContacts.None);
            Facing = new Vector3(0f, 0f, -1f);
            Health = new Health(spec.MaxHealth);
            StatusEffects = new StatusEffectHealth(Health, tick => hurt(this, tick.Damage));
            Attack = new AbilitySlot(spec.Attack.Ability);
        }

        public int Index { get; }

        // ModeSession と状態異常の与え手に使う番号。0 はプレイヤーなので 1 から振る。
        public int ActorId => Index + 1;

        public int RoomIndex { get; }

        public EnemySpec Spec { get; }

        public Vector3 Spawn { get; }

        public CapsuleMover Mover { get; }

        public Health Health { get; }

        public StatusEffectHealth StatusEffects { get; }

        public AbilitySlot Attack { get; }

        public BehaviorTree Brain { get; internal set; }

        public Vector3 Position => Mover.Position;

        public float Radius => Spec.Radius;

        public Vector3 Facing { get; internal set; }

        public bool IsAwake { get; internal set; }

        public bool IsDead => Health.IsDead;

        public bool IsAttacking => Attack.IsRunning;

        public bool IsDashing => Dash.IsActive;

        // 溜めの間は Game.Step が動かさないので、歩いていないとみなす。
        public bool IsMoving => MoveSpeed > 0f && !IsAttacking;

        // 被弾の姿を見せる残りの秒。
        public float HurtSeconds { get; internal set; }

        public bool IsHurt => HurtSeconds > 0f;

        // 毎フレーム動く向き (水平・長さ 1) と速さ。止まるなら速さが 0。
        public Vector3 MoveDirection { get; private set; }

        public float MoveSpeed { get; private set; }

        internal DashMotion Dash { get; } = new DashMotion();

        internal float VerticalSpeed { get; set; }

        internal void Steer(Vector3 direction, float speed)
        {
            if (!WorldGeometry.TryHorizontalDirection(direction, out var flat) || !(speed > 0f))
            {
                Halt();
                return;
            }

            MoveDirection = flat;
            MoveSpeed = speed;
        }

        internal void Halt()
        {
            MoveDirection = Vector3.Zero;
            MoveSpeed = 0f;
        }

        // 速さ 0 の突進は止まって待つのと見分けが付かず、木が走り終えるのを待つだけになるので断る。
        internal bool BeginDash(Vector3 direction, float speed, float seconds)
        {
            if (!(speed > 0f) || !Dash.Begin(direction, speed, seconds))
            {
                return false;
            }

            MoveDirection = Dash.Direction;
            MoveSpeed = Dash.Speed;
            return true;
        }

        internal void StopDash()
        {
            if (!Dash.IsActive)
            {
                return;
            }

            Dash.Stop();
            Halt();
        }

        // 走り終えた刻みで止まるので、次の刻みから木が決めた歩きに戻る。
        internal Vector3 AdvanceDash(float deltaSeconds)
        {
            var moved = Dash.Advance(deltaSeconds);
            if (!Dash.IsActive)
            {
                Halt();
            }

            return moved;
        }
    }
}
