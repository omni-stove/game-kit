using System;
using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // カメラの向きを角度で書かせず高さと離れ方から出すのは、調整する人が「どこから見るか」で考え、道の奥行きを変えても見る先がずれないようにするため。
    public sealed class ViewSpec
    {
        public const float DefaultCameraHeight = 3.4f;
        public const float DefaultCameraDistance = 8.5f;
        public const float DefaultLookHeight = 1f;
        public const float DefaultFieldOfView = 38f;
        public const float DefaultFollowSharpness = 6f;
        public const string DefaultHitPulse = ScreenEffectSpec.HitId;
        public const string DefaultSpecialPulse = ScreenEffectSpec.SpecialId;
        public const float DefaultNearClip = 0.1f;
        public const float DefaultFarClip = 200f;
        public const float DefaultDownTilt = 90f;
        public const float DefaultLaunchedTilt = 45f;
        public const float DefaultGroundThickness = 0.1f;
        public const float DefaultGroundFront = 1.5f;
        public const float DefaultBackdropGap = 0.5f;
        public const float DefaultBackdropHeight = 4f;
        public const float DefaultPropSize = 0.8f;
        public const float DefaultPickupSize = 0.35f;

        public const float MaxFieldOfView = 170f;

        public static readonly HealthBarSpec DefaultHealthBar = new HealthBarSpec(width: 1f, height: 0.1f, depth: 0.1f, gap: 0.3f);

        // 状態ごとに絵を全て揃えなくても見せられるよう、既定の表は FighterClips が引き直す元のキーだけを書く。
        public static readonly FlipbookStateMap DefaultFlipbook = new FlipbookStateMap(
            new[]
            {
                new FlipbookStateClip(FighterClips.IdleKey, FighterClips.IdleKey),
                new FlipbookStateClip(FighterClips.WalkKey, FighterClips.WalkKey),
                new FlipbookStateClip(FighterClips.AttackKey, FighterClips.AttackKey),
                new FlipbookStateClip(FighterClips.HurtKey, FighterClips.HurtKey),
                new FlipbookStateClip(FighterClips.DownKey, FighterClips.DownKey),
            },
            FighterClips.IdleKey);

        public static readonly ViewSpec Default = new ViewSpec();

        public ViewSpec(
            float cameraHeight = DefaultCameraHeight,
            float cameraDistance = DefaultCameraDistance,
            float lookHeight = DefaultLookHeight,
            float fieldOfView = DefaultFieldOfView,
            float followSharpness = DefaultFollowSharpness,
            string hitPulse = DefaultHitPulse,
            string specialPulse = DefaultSpecialPulse,
            HealthBarSpec healthBar = null,
            float nearClip = DefaultNearClip,
            float farClip = DefaultFarClip,
            float downTilt = DefaultDownTilt,
            float launchedTilt = DefaultLaunchedTilt,
            float groundThickness = DefaultGroundThickness,
            float groundFront = DefaultGroundFront,
            float backdropGap = DefaultBackdropGap,
            float backdropHeight = DefaultBackdropHeight,
            float propSize = DefaultPropSize,
            float pickupSize = DefaultPickupSize,
            FlipbookStateMap flipbook = null)
        {
            CameraHeight = SpecGuard.Finite(cameraHeight, nameof(cameraHeight));
            CameraDistance = SpecGuard.PositiveFinite(cameraDistance, nameof(cameraDistance));
            LookHeight = SpecGuard.Finite(lookHeight, nameof(lookHeight));
            if (!(fieldOfView > 0f && fieldOfView <= MaxFieldOfView))
            {
                throw new ArgumentOutOfRangeException(nameof(fieldOfView), fieldOfView, nameof(fieldOfView) + " must be greater than 0 and at most 170");
            }

            FieldOfView = fieldOfView;
            FollowSharpness = SpecGuard.NonNegativeFinite(followSharpness, nameof(followSharpness));
            HitPulse = SpecGuard.ReferenceId(hitPulse);
            SpecialPulse = SpecGuard.ReferenceId(specialPulse);
            HealthBar = healthBar ?? DefaultHealthBar;
            NearClip = SpecGuard.PositiveFinite(nearClip, nameof(nearClip));
            FarClip = SpecGuard.PositiveFinite(farClip, nameof(farClip));
            if (!(FarClip > NearClip))
            {
                throw new ArgumentOutOfRangeException(nameof(farClip), farClip, nameof(farClip) + " must be farther than nearClip");
            }

            DownTilt = SpecGuard.Finite(downTilt, nameof(downTilt));
            LaunchedTilt = SpecGuard.Finite(launchedTilt, nameof(launchedTilt));
            GroundThickness = SpecGuard.PositiveFinite(groundThickness, nameof(groundThickness));
            GroundFront = SpecGuard.NonNegativeFinite(groundFront, nameof(groundFront));
            BackdropGap = SpecGuard.NonNegativeFinite(backdropGap, nameof(backdropGap));
            BackdropHeight = SpecGuard.PositiveFinite(backdropHeight, nameof(backdropHeight));
            PropSize = SpecGuard.PositiveFinite(propSize, nameof(propSize));
            PickupSize = SpecGuard.PositiveFinite(pickupSize, nameof(pickupSize));
            Flipbook = flipbook ?? DefaultFlipbook;

            // 先読みを付けないのは、区画の端で止まるカメラが先読みで区画の外を映さないようにするため。遅れの上限を付けないのは、区画を抜けた後に次の区画へ流す動きを途中で引き寄せないため。
            CameraFollow = new CameraFollowSpec(
                halfLifeSeconds: FollowSharpness > 0f ? (float)(Math.Log(2.0) / FollowSharpness) : 0f,
                lookaheadSeconds: 0f,
                lookaheadMaxDistance: 0f,
                maxLagDistance: float.MaxValue);
        }

        public float CameraHeight { get; }

        public float CameraDistance { get; }

        public float LookHeight { get; }

        public float FieldOfView { get; }

        public float FollowSharpness { get; }

        public CameraFollowSpec CameraFollow { get; }

        public float NearClip { get; }

        public float FarClip { get; }

        // 倒れたことと吹き飛んだことを、差し替えの絵が無い仮の形でも分かるよう、体を傾ける角度を持つ。
        public float DownTilt { get; }

        public float LaunchedTilt { get; }

        public string HitPulse { get; }

        public string SpecialPulse { get; }

        public HealthBarSpec HealthBar { get; }

        public float GroundThickness { get; }

        public float GroundFront { get; }

        public float BackdropGap { get; }

        public float BackdropHeight { get; }

        public float PropSize { get; }

        public float PickupSize { get; }

        // 自機と敵の差し替えの絵に SpriteFlipbook があるとき、状態キーから流すクリップを引く表。
        public FlipbookStateMap Flipbook { get; }

        public float HalfWidth(float aspect)
        {
            var rise = CameraHeight - LookHeight;
            var reach = (float)Math.Sqrt((rise * rise) + (CameraDistance * CameraDistance));
            var halfHeight = reach * (float)Math.Tan(FieldOfView * Math.PI / 360.0);
            return halfHeight * (aspect > 0f && !float.IsInfinity(aspect) ? aspect : 1f);
        }
    }
}
