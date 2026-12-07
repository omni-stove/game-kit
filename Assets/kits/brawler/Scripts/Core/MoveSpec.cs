using System;
using GameKit.Core;
using GameKit.World;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class MoveSpec
    {
        public const string DefaultHitStop = HitStopSpec.LightId;

        public MoveSpec(
            string id,
            int startup,
            int active,
            int recovery,
            float boxX,
            float boxY,
            float boxWidth,
            float boxHeight,
            int damage,
            int hitstun = 0,
            float knockback = 0f,
            float launch = 0f,
            bool knockdown = false,
            string hitStop = DefaultHitStop,
            string next = null,
            int healthCost = 0,
            float advance = 0f,
            int invincible = 0,
            bool grab = false)
        {
            Id = SpecLists.Id(id, nameof(id));
            Startup = SpecGuard.AtLeast(startup, 1, nameof(startup));
            Active = SpecGuard.AtLeast(active, 1, nameof(active));
            Recovery = SpecGuard.NonNegative(recovery, nameof(recovery));
            if (float.IsNaN(boxX) || float.IsInfinity(boxX))
            {
                throw new ArgumentOutOfRangeException(nameof(boxX), boxX, nameof(boxX) + " must be finite");
            }

            BoxX = SpecGuard.Finite(boxX, nameof(boxX));
            BoxY = SpecGuard.NonNegativeFinite(boxY, nameof(boxY));
            BoxWidth = SpecGuard.PositiveFinite(boxWidth, nameof(boxWidth));
            BoxHeight = SpecGuard.PositiveFinite(boxHeight, nameof(boxHeight));
            Damage = SpecGuard.NonNegative(damage, nameof(damage));
            Hitstun = SpecGuard.NonNegative(hitstun, nameof(hitstun));
            Knockback = SpecGuard.NonNegativeFinite(knockback, nameof(knockback));
            Launch = SpecGuard.NonNegativeFinite(launch, nameof(launch));
            Knockdown = knockdown;
            HitStop = SpecLists.Id(hitStop, nameof(hitStop));
            Next = string.IsNullOrWhiteSpace(next) ? null : next.Trim();
            HealthCost = SpecGuard.NonNegative(healthCost, nameof(healthCost));
            Advance = SpecGuard.NonNegativeFinite(advance, nameof(advance));
            Invincible = SpecGuard.NonNegative(invincible, nameof(invincible));
            Grab = grab;

            // のけぞりが 0 で浮かせもしない技は、当てても相手が止まらないので、読み込みで断る。
            if (Hitstun == 0 && !KnocksAirborne)
            {
                throw new ArgumentOutOfRangeException(nameof(hitstun), hitstun, nameof(hitstun) + " must be at least 1 unless the move knocks down or launches");
            }

            if (Grab && Next != null)
            {
                throw new ArgumentException("a grab cannot chain into another move", nameof(next));
            }
        }

        public string Id { get; }

        public int Startup { get; }

        public int Active { get; }

        public int Recovery { get; }

        public int TotalFrames => Startup + Active + Recovery;

        public float BoxX { get; }

        public float BoxY { get; }

        public float BoxWidth { get; }

        public float BoxHeight { get; }

        // 横 (x) と高さ (y) の当たり。奥行き (z) は箱にせず Tuning.WithinHitDepth で比べる (帯の上で前後に並ぶ者を、見た目の重なりではなく決まった幅で当てるため)。
        public Aabb2 HitBox(Fighter attacker)
        {
            if (attacker == null)
            {
                throw new ArgumentNullException(nameof(attacker));
            }

            return Aabb2.FromFeet(new System.Numerics.Vector2(attacker.X + (attacker.Facing * BoxX), attacker.Y + BoxY), BoxWidth, BoxHeight);
        }

        public int Damage { get; }

        public int Hitstun { get; }

        public float Knockback { get; }

        public float Launch { get; }

        public bool Knockdown { get; }

        public string HitStop { get; }

        public string Next { get; }

        public int HealthCost { get; }

        public float Advance { get; }

        public int Invincible { get; }

        public bool Grab { get; }

        public bool KnocksAirborne => Knockdown || Launch > 0f;

        public bool IsActiveAt(int frame)
        {
            return frame > Startup && frame <= Startup + Active;
        }
    }
}
