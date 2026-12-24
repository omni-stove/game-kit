using System;
using System.Numerics;
using GameKit.Core;

namespace Shmup.Core
{
    // 自機と画面の遊びの値。画面は左下を (0, 0)、右上を (fieldWidth, fieldHeight) とし、上を +y とする。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Spec
    {
        public const int DefaultStepsPerSecond = 60;
        public const int DefaultMaxStepsPerFrame = 5;
        public const float DefaultFieldWidth = 384f;
        public const float DefaultFieldHeight = 448f;
        public const float DefaultFieldMargin = 16f;
        public const int DefaultEnemyBulletCapacity = 2048;
        public const int DefaultShotCapacity = 256;
        public const float DefaultPlayerEdge = 8f;
        public const float DefaultMoveSpeed = 240f;
        public const float DefaultFocusSpeed = 100f;
        public const float DefaultStickDeadZone = 0.2f;
        public const float DefaultHitRadius = 2.5f;
        public const float DefaultGrazeRadius = 16f;
        public const int DefaultLives = 3;
        public const int DefaultBombs = 3;
        public const float DefaultBombSeconds = 2f;
        public const float DefaultHitInvincibleSeconds = 2f;
        public const float DefaultBlinkSeconds = HitInvulnerability.DefaultBlinkSeconds;
        public const int DefaultGrazeScore = 10;
        public const bool DefaultPhaseClearsBullets = true;
        public const string DefaultPlayerVisualId = "player.ship";
        public const string DefaultHitboxVisualId = "player.hitbox";
        public const string DefaultBombVisualId = "player.bomb";
        public const float DefaultEnemyHitSeconds = 0.1f;
        public const float DefaultEnemyDownSeconds = 1f;
        public const int DefaultMaxReplays = ReplaySpec.DefaultMaxReplays;

        public static readonly Vector2 DefaultPlayerStart = new Vector2(DefaultFieldWidth / 2f, 48f);

        public Spec(
            int stepsPerSecond = DefaultStepsPerSecond,
            int maxStepsPerFrame = DefaultMaxStepsPerFrame,
            float fieldWidth = DefaultFieldWidth,
            float fieldHeight = DefaultFieldHeight,
            float fieldMargin = DefaultFieldMargin,
            int enemyBulletCapacity = DefaultEnemyBulletCapacity,
            int shotCapacity = DefaultShotCapacity,
            Vector2? playerStart = null,
            float playerEdge = DefaultPlayerEdge,
            float moveSpeed = DefaultMoveSpeed,
            float focusSpeed = DefaultFocusSpeed,
            float stickDeadZone = DefaultStickDeadZone,
            float hitRadius = DefaultHitRadius,
            float grazeRadius = DefaultGrazeRadius,
            int lives = DefaultLives,
            int bombs = DefaultBombs,
            float bombSeconds = DefaultBombSeconds,
            float hitInvincibleSeconds = DefaultHitInvincibleSeconds,
            int grazeScore = DefaultGrazeScore,
            bool phaseClearsBullets = DefaultPhaseClearsBullets,
            ShotSpec shot = null,
            ShotSpec focusShot = null,
            string playerVisualId = DefaultPlayerVisualId,
            string hitboxVisualId = DefaultHitboxVisualId,
            string bombVisualId = DefaultBombVisualId,
            float blinkSeconds = DefaultBlinkSeconds,
            FlipbookStateMap playerFlipbook = null,
            FlipbookStateMap enemyFlipbook = null,
            float enemyHitSeconds = DefaultEnemyHitSeconds,
            float enemyDownSeconds = DefaultEnemyDownSeconds,
            int maxReplays = DefaultMaxReplays)
        {
            StepsPerSecond = SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            MaxStepsPerFrame = SpecGuard.AtLeast(maxStepsPerFrame, 1, nameof(maxStepsPerFrame));
            FieldWidth = SpecGuard.PositiveFinite(fieldWidth, nameof(fieldWidth));
            FieldHeight = SpecGuard.PositiveFinite(fieldHeight, nameof(fieldHeight));
            FieldMargin = SpecGuard.NonNegativeFinite(fieldMargin, nameof(fieldMargin));
            EnemyBulletCapacity = SpecGuard.AtLeast(enemyBulletCapacity, 1, nameof(enemyBulletCapacity));
            ShotCapacity = SpecGuard.AtLeast(shotCapacity, 1, nameof(shotCapacity));

            PlayerEdge = SpecGuard.NonNegativeFinite(playerEdge, nameof(playerEdge));
            if (!(PlayerEdge * 2f < FieldWidth && PlayerEdge * 2f < FieldHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(playerEdge), playerEdge, "playerEdge must leave room to move inside the field");
            }

            // 既定の高さを playerEdge より下にしないのは、playerEdge だけを大きくしたときに自機の動ける範囲の外から始めないようにするため。
            var start = playerStart ?? new Vector2(FieldWidth / 2f, Math.Max(PlayerEdge, Math.Min(DefaultPlayerStart.Y, FieldHeight / 2f)));
            if (!(start.X >= PlayerEdge && start.X <= FieldWidth - PlayerEdge && start.Y >= PlayerEdge && start.Y <= FieldHeight - PlayerEdge))
            {
                throw new ArgumentOutOfRangeException(nameof(playerStart), start, "playerStart must be inside the field, playerEdge away from its sides");
            }

            PlayerStart = start;
            MoveSpeed = SpecGuard.PositiveFinite(moveSpeed, nameof(moveSpeed));
            FocusSpeed = SpecGuard.PositiveFinite(focusSpeed, nameof(focusSpeed));
            StickDeadZone = SpecGuard.Fraction(stickDeadZone, nameof(stickDeadZone));
            if (StickDeadZone >= 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(stickDeadZone), stickDeadZone, "stickDeadZone must be below 1, or the player can never move");
            }

            HitRadius = SpecGuard.NonNegativeFinite(hitRadius, nameof(hitRadius));
            GrazeRadius = SpecGuard.NonNegativeFinite(grazeRadius, nameof(grazeRadius));
            if (GrazeRadius < HitRadius)
            {
                throw new ArgumentOutOfRangeException(nameof(grazeRadius), grazeRadius, "grazeRadius must be at least hitRadius");
            }

            Lives = SpecGuard.AtLeast(lives, 1, nameof(lives));
            Bombs = SpecGuard.NonNegative(bombs, nameof(bombs));
            BombSeconds = SpecGuard.NonNegativeFinite(bombSeconds, nameof(bombSeconds));
            HitInvincibleSeconds = SpecGuard.NonNegativeFinite(hitInvincibleSeconds, nameof(hitInvincibleSeconds));
            BlinkSeconds = SpecGuard.PositiveFinite(blinkSeconds, nameof(blinkSeconds));
            GrazeScore = SpecGuard.NonNegative(grazeScore, nameof(grazeScore));
            PhaseClearsBullets = phaseClearsBullets;
            Shot = shot ?? ShotSpec.DefaultWide;
            FocusShot = focusShot ?? ShotSpec.DefaultFocused;
            PlayerVisualId = SpecGuard.ReferenceId(playerVisualId);
            HitboxVisualId = SpecGuard.ReferenceId(hitboxVisualId);
            BombVisualId = SpecGuard.ReferenceId(bombVisualId);
            PlayerFlipbook = playerFlipbook ?? FlipbookStates.DefaultMap;
            EnemyFlipbook = enemyFlipbook ?? FlipbookStates.DefaultMap;
            EnemyHitSeconds = SpecGuard.NonNegativeFinite(enemyHitSeconds, nameof(enemyHitSeconds));
            EnemyDownSeconds = SpecGuard.NonNegativeFinite(enemyDownSeconds, nameof(enemyDownSeconds));
            MaxReplays = SpecGuard.AtLeast(maxReplays, 1, nameof(maxReplays));
        }

        public static Spec Default { get; } = new Spec();

        // 弾も弾幕もこの刻みで進める。弾幕の形がフレームの速さで変わらないようにするため。
        public int StepsPerSecond { get; }

        // 止まったフレームの後に刻みを溜め込んで追いつけなくならないよう、1 フレームに回す刻みの数を切る。
        public int MaxStepsPerFrame { get; }

        public float FieldWidth { get; }

        public float FieldHeight { get; }

        public float FieldMargin { get; }

        public int EnemyBulletCapacity { get; }

        public int ShotCapacity { get; }

        public Vector2 PlayerStart { get; }

        public float PlayerEdge { get; }

        public float MoveSpeed { get; }

        public float FocusSpeed { get; }

        public float StickDeadZone { get; }

        public float HitRadius { get; }

        public float GrazeRadius { get; }

        public int Lives { get; }

        // 被弾して次の自機になったときも、この数に戻す。ボムを抱えたまま落ちた分を次の自機へ持ち越させないため。
        public int Bombs { get; }

        public float BombSeconds { get; }

        public float HitInvincibleSeconds { get; }

        // 被弾の後の無敵の間、自機を点けている間と消している間のそれぞれの秒。
        public float BlinkSeconds { get; }

        public int GrazeScore { get; }

        public bool PhaseClearsBullets { get; }

        public ShotSpec Shot { get; }

        public ShotSpec FocusShot { get; }

        public string PlayerVisualId { get; }

        public string HitboxVisualId { get; }

        public string BombVisualId { get; }

        public FlipbookStateMap PlayerFlipbook { get; }

        // 敵ごとに表を持たせないのは、クリップの Id が敵ごとのプレハブの SpriteFlipbook の中で解かれ、同じ表のまま絵を敵ごとに替えられるため。
        public FlipbookStateMap EnemyFlipbook { get; }

        public float EnemyHitSeconds { get; }

        // 倒れた敵の見た目を残す秒の上限。繰り返すクリップは流し終わらないので、この秒で消す。
        public float EnemyDownSeconds { get; }

        // 保存して残す記録の数。超えた分は古いものから消す。
        public int MaxReplays { get; }

        public float StepSeconds => 1f / StepsPerSecond;

        public PlayArea Area => new PlayArea(Vector2.Zero, new Vector2(FieldWidth, FieldHeight), FieldMargin);
    }
}
