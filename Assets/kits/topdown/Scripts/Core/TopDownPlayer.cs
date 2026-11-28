using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    // 状態だけを持ち、動かす規則は TopDownGame に置く。敵とプレイヤーの当たり方を 1 か所で決めるため。
    public sealed class TopDownPlayer
    {
        public const int ActorId = 0;

        internal TopDownPlayer(TopDownSpec spec, StaminaSpec stamina, IWorldCollision world, Vector3 spawn)
        {
            Spec = spec;
            Mover = new CapsuleMover(world, spec.Mover, spec.PlayerRadius, spec.PlayerHeight, new Vector3(0f, spec.PlayerHeight * 0.5f, 0f));
            Mover.Place(spawn, CapsuleContacts.None);
            Facing = new Vector3(0f, 0f, 1f);
            Health = new Health(spec.PlayerMaxHealth);
            Stamina = new StaminaMeter(stamina);
            StatusEffects = new StatusEffects();
            Dodge = new AbilitySlot(spec.Dodge);
            Attack = new AbilitySlot(spec.Attack.Ability);
        }

        public TopDownSpec Spec { get; }

        public CapsuleMover Mover { get; }

        public Health Health { get; }

        public StaminaMeter Stamina { get; }

        public StatusEffects StatusEffects { get; }

        public AbilitySlot Dodge { get; }

        public AbilitySlot Attack { get; }

        public Vector3 Position => Mover.Position;

        public float Radius => Spec.PlayerRadius;

        public Vector3 Facing { get; internal set; }

        public bool IsDodging => Dodge.IsRunning;

        public bool IsAttacking => Attack.IsRunning;

        public bool IsInvulnerable => IsDodging && Spec.DodgeInvulnerable;

        public Vector3 DodgeDirection { get; internal set; }

        internal float DodgeRemaining { get; set; }

        internal float VerticalSpeed { get; set; }
    }
}
