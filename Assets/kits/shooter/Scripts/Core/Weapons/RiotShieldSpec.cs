using System;

namespace Shooter.Core
{
    // 盾を武器として持つときの部品。持っている間は前に盾を出して弾を止め、撃つ代わりに盾で殴る。
    public sealed class RiotShieldSpec
    {
        public const float DefaultBlockArcDegrees = 120f;

        // 体の前を肩から膝まで隠す大きさ。
        public const float DefaultWidth = 0.6f;
        public const float DefaultHeight = 1.2f;

        public const float DefaultMoveSpeedMultiplier = 0.8f;

        public const int DefaultBashDamage = 40;
        public const float DefaultBashReach = 1.6f;
        public const float DefaultBashArcDegrees = 90f;
        public const float DefaultBashSwingSeconds = 0.6f;
        public const float DefaultBashCooldownSeconds = 0.5f;
        public const float DefaultBashImpactSeconds = 0.25f;
        public const float DefaultBashLungeDistance = 0.5f;

        public const float MaxBlockArcDegrees = 360f;

        // 持ち主の原点 (体の中心) から盾の板の中心までの前への距離と、板の厚さ (m)。体の半径 (0.5m) より前に出し、体と重ねない。
        // オフラインの仮の板 (HeldRiotShield) とサーバーの当たり (ServerHitboxes) が同じ所に板を置くよう、ここ 1 か所に持つ。
        public const float HeldForward = 0.6f;
        public const float HeldThickness = 0.05f;

        public static readonly MeleeSpec DefaultBash = new MeleeSpec(
            DefaultBashDamage,
            DefaultBashReach,
            DefaultBashArcDegrees,
            DefaultBashSwingSeconds,
            DefaultBashCooldownSeconds,
            DefaultBashImpactSeconds,
            DefaultBashLungeDistance);

        public static readonly RiotShieldSpec Default = new RiotShieldSpec();

        public RiotShieldSpec(
            float blockArcDegrees = DefaultBlockArcDegrees,
            float width = DefaultWidth,
            float height = DefaultHeight,
            float moveSpeedMultiplier = DefaultMoveSpeedMultiplier,
            MeleeSpec bash = null,
            RiotShieldRestSpec rest = null,
            RiotShieldSwaySpec sway = null)
        {
            if (!(blockArcDegrees > 0f && blockArcDegrees <= MaxBlockArcDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(blockArcDegrees), blockArcDegrees, nameof(blockArcDegrees) + " must be greater than 0 and at most 360");
            }

            RequirePositiveFinite(width, nameof(width));
            RequirePositiveFinite(height, nameof(height));

            // 1 を超える値は受け付けない。盾を持つほうが速く動けると、撃てない代わりの重さが無くなる。
            if (!(moveSpeedMultiplier > 0f && moveSpeedMultiplier <= 1f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(moveSpeedMultiplier), moveSpeedMultiplier, nameof(moveSpeedMultiplier) + " must be greater than 0 and at most 1");
            }

            BlockArcDegrees = blockArcDegrees;
            Width = width;
            Height = height;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            Bash = bash ?? DefaultBash;
            Rest = rest;
            Sway = sway ?? RiotShieldSwaySpec.Default;
        }

        // 盾の正面を中心にした扇の全体の角度。撃った者がこの扇の外にいれば、盾の板に当たっても止めずに持ち主へ通す。
        public float BlockArcDegrees { get; }

        // 差し替えの見た目が無いときに作る板の幅と高さ (m)。
        public float Width { get; }

        public float Height { get; }

        // 武器の MoveSpeedMultiplier とは別に、盾を構えている間だけ掛ける。走って盾を下げている間は掛けない。
        public float MoveSpeedMultiplier { get; }

        // プレイヤーの近接攻撃と同じ形にし、当たりの探し方 (MeleeStrike) と振りの進め方 (MeleeSwing) を共有する。
        public MeleeSpec Bash { get; }

        // 空なら盾はいつも正面に構える (ライオットシールド)。あれば普段はこの構えで脇に持ち、覗き込みのボタンを押している間だけ正面に構える (丸盾)。
        public RiotShieldRestSpec Rest { get; }

        public bool GuardsOnAim => Rest != null;

        // 歩くと盾が揺れ、当たり判定も一緒に動く。
        public RiotShieldSwaySpec Sway { get; }

        private static void RequirePositiveFinite(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be positive and finite");
            }
        }
    }

    /// <summary>
    /// 盾を持って歩いたときの揺れ。位置と向きは持ち主から見た向き (右が +X・上が +Y)。左右の 1 往復が 2 歩で、
    /// 速さが <see cref="ReferenceSpeed"/> のとき各幅のとおりに揺れ、それより速いと <see cref="MaxScale"/> 倍まで速さに比べて大きくなる。
    /// 位置は <see cref="HorizontalMeters"/> から <see cref="PitchDegrees"/> を 0 にすると揺れない。
    /// 走って盾を下げている間は、左右 1 往復に 1 回、腕の振りに合わせて構えの位置へ <see cref="SprintLift"/> の割合まで持ち上げる。
    /// </summary>
    public sealed class RiotShieldSwaySpec
    {
        public const float DefaultHorizontalMeters = 0.028f;
        public const float DefaultVerticalMeters = 0.018f;

        // 全力疾走 (8 m/s) で毎秒 3 歩前後、歩き (5 m/s) で毎秒 2 歩前後になる人の歩調に合わせる。
        public const float DefaultCyclesPerMeter = 0.19f;
        public const float DefaultReferenceSpeed = 5f;
        public const float DefaultMaxScale = 1.6f;
        public const float DefaultSharpness = 8f;
        public const float DefaultRollDegrees = 3.5f;
        public const float DefaultYawDegrees = 2f;
        public const float DefaultPitchDegrees = 1.5f;

        // 下げた位置 (BulletShield) は画面の外なので、構えの近くまで戻さないと腕を振っても盾が目に入らない。
        public const float DefaultSprintLift = 0.9f;

        public static readonly RiotShieldSwaySpec Default = new RiotShieldSwaySpec();

        /// <summary>揺れない盾。揺れを持たない盾の板 (盾持ちの Bot の板) に使う。</summary>
        public static readonly RiotShieldSwaySpec Still = new RiotShieldSwaySpec(0f, 0f, rollDegrees: 0f, yawDegrees: 0f, pitchDegrees: 0f, sprintLift: 0f);

        public RiotShieldSwaySpec(
            float horizontalMeters = DefaultHorizontalMeters,
            float verticalMeters = DefaultVerticalMeters,
            float cyclesPerMeter = DefaultCyclesPerMeter,
            float referenceSpeed = DefaultReferenceSpeed,
            float maxScale = DefaultMaxScale,
            float sharpness = DefaultSharpness,
            float rollDegrees = DefaultRollDegrees,
            float yawDegrees = DefaultYawDegrees,
            float pitchDegrees = DefaultPitchDegrees,
            float sprintLift = DefaultSprintLift)
        {
            HorizontalMeters = NonNegative(horizontalMeters, nameof(horizontalMeters));
            VerticalMeters = NonNegative(verticalMeters, nameof(verticalMeters));
            CyclesPerMeter = NonNegative(cyclesPerMeter, nameof(cyclesPerMeter));
            ReferenceSpeed = Positive(referenceSpeed, nameof(referenceSpeed));
            MaxScale = Positive(maxScale, nameof(maxScale));
            Sharpness = Positive(sharpness, nameof(sharpness));
            RollDegrees = NonNegative(rollDegrees, nameof(rollDegrees));
            YawDegrees = NonNegative(yawDegrees, nameof(yawDegrees));
            PitchDegrees = NonNegative(pitchDegrees, nameof(pitchDegrees));
            if (!(sprintLift >= 0f && sprintLift <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(sprintLift), sprintLift, nameof(sprintLift) + " must be within [0, 1]");
            }

            SprintLift = sprintLift;
        }

        public float HorizontalMeters { get; }

        public float VerticalMeters { get; }

        public float CyclesPerMeter { get; }

        public float ReferenceSpeed { get; }

        public float MaxScale { get; }

        public float Sharpness { get; }

        public float RollDegrees { get; }

        public float YawDegrees { get; }

        public float PitchDegrees { get; }

        /// <summary>走って盾を下げている間に、腕を前へ振りきったところで下げた位置から構えの位置へ戻す割合 (0 から 1)。0 なら下げたまま。</summary>
        public float SprintLift { get; }

        /// <summary>どの値も <see cref="Default"/> と同じなら true。JSON に書くかどうかを決めるのに使う。</summary>
        public bool IsDefault =>
            HorizontalMeters == DefaultHorizontalMeters && VerticalMeters == DefaultVerticalMeters && CyclesPerMeter == DefaultCyclesPerMeter
            && ReferenceSpeed == DefaultReferenceSpeed && MaxScale == DefaultMaxScale && Sharpness == DefaultSharpness
            && RollDegrees == DefaultRollDegrees && YawDegrees == DefaultYawDegrees && PitchDegrees == DefaultPitchDegrees
            && SprintLift == DefaultSprintLift;

        private static float NonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be a non-negative finite number");
            }

            return value;
        }

        private static float Positive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be a positive finite number");
            }

            return value;
        }
    }

    // ガードしていない間の盾の置き方。持ち主の原点 (体の中心) から見た位置で、右が +X・前が +Z、向きは上から見て右回りが +。
    public sealed class RiotShieldRestSpec
    {
        // 左の腕に提げ、外へ向けて左の脇腹だけを隠す置き方。
        public const float DefaultRight = -0.45f;
        public const float DefaultForward = 0.3f;
        public const float DefaultYawDegrees = -70f;

        public const float MaxYawDegrees = 180f;

        public static readonly RiotShieldRestSpec Default = new RiotShieldRestSpec();

        public RiotShieldRestSpec(float right = DefaultRight, float forward = DefaultForward, float yawDegrees = DefaultYawDegrees)
        {
            RequireFinite(right, nameof(right));
            RequireFinite(forward, nameof(forward));
            if (!(yawDegrees >= -MaxYawDegrees && yawDegrees <= MaxYawDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(yawDegrees), yawDegrees, nameof(yawDegrees) + " must be between -180 and 180");
            }

            Right = right;
            Forward = forward;
            YawDegrees = yawDegrees;
        }

        public float Right { get; }

        public float Forward { get; }

        public float YawDegrees { get; }

        private static void RequireFinite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be finite");
            }
        }
    }
}
