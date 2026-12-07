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

        public const float MaxFieldOfView = 170f;

        public static readonly HealthBarSpec DefaultHealthBar = new HealthBarSpec(width: 1f, height: 0.1f, depth: 0.1f, gap: 0.3f);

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
            float launchedTilt = DefaultLaunchedTilt)
        {
            CameraHeight = SpawnSpec.Finite(cameraHeight, nameof(cameraHeight));
            CameraDistance = SpecGuard.PositiveFinite(cameraDistance, nameof(cameraDistance));
            LookHeight = SpawnSpec.Finite(lookHeight, nameof(lookHeight));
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

            // 追うのは core の CameraRig。1 秒あたりに寄る割合を、残りが半分になるまでの秒に直して渡す。
            // 先読みを付けないのは、区画の端で止まるカメラが先読みで区画の外を映さないようにするため。遅れの上限を付けないのは、区画を抜けた後に次の区画へ流す動きを途中で引き寄せないため。
            CameraFollow = new CameraFollowSpec(
                halfLifeSeconds: FollowSharpness > 0f ? (float)(Math.Log(2.0) / FollowSharpness) : 0f,
                lookaheadSeconds: 0f,
                lookaheadMaxDistance: 0f,
                maxLagDistance: float.MaxValue);
        }

        // 道の奥行きの真ん中の高さ 0 から測った、カメラの高さ。
        public float CameraHeight { get; }

        // 道の奥行きの真ん中から手前へ、カメラを離す長さ。
        public float CameraDistance { get; }

        // カメラが向く先の高さ。体の真ん中あたりにすると、跳んだ者も足元も映る。
        public float LookHeight { get; }

        // 縦の視野角 (度)。
        public float FieldOfView { get; }

        // 1 秒あたりに追う先へ寄る割合。0 なら追う先へすぐ移る。
        public float FollowSharpness { get; }

        // FollowSharpness から作った、core の CameraRig に渡す追従の値。
        public CameraFollowSpec CameraFollow { get; }

        // カメラが描く手前と奥の長さ。
        public float NearClip { get; }

        public float FarClip { get; }

        // 倒れている間に寝かせる角度と、浮いている間に傾ける角度 (度)。吹き飛んだことが絵が無くても分かるようにする。
        public float DownTilt { get; }

        public float LaunchedTilt { get; }

        // 当てたときと必殺を出したときに送る画面効果の pulse の Id。空なら送らない。
        public string HitPulse { get; }

        public string SpecialPulse { get; }

        // 体の頭の上に浮かべる仮の体力バーの寸法と、頭との隙間。
        public HealthBarSpec HealthBar { get; }

        // 道の奥行きの真ん中で、画面の端から端までが横にどれだけの長さを映すかの半分。
        public float HalfWidth(float aspect)
        {
            var rise = CameraHeight - LookHeight;
            var reach = (float)Math.Sqrt((rise * rise) + (CameraDistance * CameraDistance));
            var halfHeight = reach * (float)Math.Tan(FieldOfView * Math.PI / 360.0);
            return halfHeight * (aspect > 0f && !float.IsInfinity(aspect) ? aspect : 1f);
        }
    }
}
