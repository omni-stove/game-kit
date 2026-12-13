using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    // 状態だけを持ち、動かす規則は Game に置く。敵とプレイヤーの当たり方を 1 か所で決めるため。
    public sealed class Player
    {
        public const int ActorId = 0;

        // 状態異常の刻みは hurt に渡すのは、無敵の間は受けない・当たった知らせを出すといった規則を Game の 1 か所に置くため。
        internal Player(Spec spec, StaminaSpec stamina, IWorldCollision world, Vector3 spawn, Action<int> hurt)
        {
            if (hurt == null)
            {
                throw new ArgumentNullException(nameof(hurt));
            }

            Spec = spec;
            Mover = new CapsuleMover(world, spec.Mover, spec.PlayerRadius, spec.PlayerHeight, new Vector3(0f, spec.PlayerHeight * 0.5f, 0f));
            Mover.Place(spawn, CapsuleContacts.None);
            Facing = new Vector3(0f, 0f, 1f);
            Health = new Health(spec.PlayerMaxHealth);
            Stamina = new StaminaMeter(stamina);
            StatusEffects = new StatusEffectHealth(Health, tick => hurt(tick.Damage));
            Dodge = new AbilitySlot(spec.Dodge);
            Attack = new AbilitySlot(spec.Attack.Ability);
        }

        public Spec Spec { get; }

        public CapsuleMover Mover { get; }

        public Health Health { get; }

        public StaminaMeter Stamina { get; }

        public StatusEffectHealth StatusEffects { get; }

        public AbilitySlot Dodge { get; }

        public AbilitySlot Attack { get; }

        public Vector3 Position => Mover.Position;

        public float Radius => Spec.PlayerRadius;

        public Vector3 Facing { get; internal set; }

        public bool IsDodging => Dodge.IsRunning;

        public bool IsAttacking => Attack.IsRunning;

        public bool IsInvulnerable => IsDodging && Spec.DodgeInvulnerable;

        // 直前の刻みで水平に動いたか。壁に押し当てて動けなかった分も、入力どおりに歩いたとみなす。
        public bool IsMoving { get; internal set; }

        // 被弾の姿を見せる残りの秒。
        public float HurtSeconds { get; internal set; }

        public bool IsHurt => HurtSeconds > 0f;

        internal DashMotion DodgeMotion { get; } = new DashMotion();

        internal float VerticalSpeed { get; set; }
    }
}
