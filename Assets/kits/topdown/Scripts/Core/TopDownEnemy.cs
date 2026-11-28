using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    // ビヘイビアツリーは刻み (既定 10 回/秒) でしか回らないので、木は「どちらへどれだけの速さで動くか」を決めるだけにし、
    // 動かすのは毎フレームの TopDownGame.Step に任せる。フレームの長さで動きが変わらないようにするため。
    public sealed class TopDownEnemy
    {
        internal TopDownEnemy(int index, int roomIndex, TopDownEnemySpec spec, IWorldCollision world, CapsuleMoverSpec mover, Vector3 spawn)
        {
            Index = index;
            RoomIndex = roomIndex;
            Spec = spec;
            Spawn = spawn;
            Mover = new CapsuleMover(world, mover, spec.Radius, spec.Height, new Vector3(0f, spec.Height * 0.5f, 0f));
            Mover.Place(spawn, CapsuleContacts.None);
            Facing = new Vector3(0f, 0f, -1f);
            Health = new Health(spec.MaxHealth);
            StatusEffects = new StatusEffects();
            Attack = new AbilitySlot(spec.Attack.Ability);
        }

        public int Index { get; }

        // ModeSession と状態異常の与え手に使う番号。0 はプレイヤーなので 1 から振る。
        public int ActorId => Index + 1;

        public int RoomIndex { get; }

        public TopDownEnemySpec Spec { get; }

        public Vector3 Spawn { get; }

        public CapsuleMover Mover { get; }

        public Health Health { get; }

        public StatusEffects StatusEffects { get; }

        public AbilitySlot Attack { get; }

        public BehaviorTree Brain { get; internal set; }

        public Vector3 Position => Mover.Position;

        public float Radius => Spec.Radius;

        public Vector3 Facing { get; internal set; }

        public bool IsAwake { get; internal set; }

        public bool IsDead => Health.IsDead;

        public bool IsAttacking => Attack.IsRunning;

        public bool IsDashing => DashRemaining > 0f;

        // 毎フレーム動く向き (水平・長さ 1) と速さ。止まるなら速さが 0。
        public Vector3 MoveDirection { get; private set; }

        public float MoveSpeed { get; private set; }

        internal float DashRemaining { get; private set; }

        internal float VerticalSpeed { get; set; }

        internal void Steer(Vector3 direction, float speed)
        {
            if (!TopDownGeometry.TryDirection(direction, out var flat) || !(speed > 0f))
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

        internal bool BeginDash(Vector3 direction, float speed, float seconds)
        {
            if (!TopDownGeometry.TryDirection(direction, out var flat) || !(speed > 0f) || !(seconds > 0f))
            {
                return false;
            }

            MoveDirection = flat;
            MoveSpeed = speed;
            DashRemaining = seconds;
            return true;
        }

        internal void StopDash()
        {
            if (DashRemaining <= 0f)
            {
                return;
            }

            DashRemaining = 0f;
            Halt();
        }

        // 残りより長いフレームでも残りの分だけ進むよう、進めてよい秒を返す。
        internal float AdvanceDash(float deltaSeconds)
        {
            var step = Math.Min(deltaSeconds, DashRemaining);
            DashRemaining -= step;
            if (DashRemaining <= 0f)
            {
                DashRemaining = 0f;
                Halt();
            }

            return step;
        }
    }
}
