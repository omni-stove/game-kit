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

        public const float MaxFieldOfView = 170f;

        public static readonly ViewSpec Default = new ViewSpec();

        public ViewSpec(
            float cameraHeight = DefaultCameraHeight,
            float cameraDistance = DefaultCameraDistance,
            float lookHeight = DefaultLookHeight,
            float fieldOfView = DefaultFieldOfView,
            float followSharpness = DefaultFollowSharpness,
            string hitPulse = DefaultHitPulse,
            string specialPulse = DefaultSpecialPulse)
        {
            CameraHeight = Finite(cameraHeight, nameof(cameraHeight));
            CameraDistance = SpecGuard.PositiveFinite(cameraDistance, nameof(cameraDistance));
            LookHeight = Finite(lookHeight, nameof(lookHeight));
            if (!(fieldOfView > 0f && fieldOfView <= MaxFieldOfView))
            {
                throw new ArgumentOutOfRangeException(nameof(fieldOfView), fieldOfView, nameof(fieldOfView) + " must be greater than 0 and at most 170");
            }

            FieldOfView = fieldOfView;
            FollowSharpness = SpecGuard.NonNegativeFinite(followSharpness, nameof(followSharpness));
            HitPulse = SpecGuard.ReferenceId(hitPulse);
            SpecialPulse = SpecGuard.ReferenceId(specialPulse);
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

        // 当てたときと必殺を出したときに送る画面効果の pulse の Id。空なら送らない。
        public string HitPulse { get; }

        public string SpecialPulse { get; }

        // 道の奥行きの真ん中で、画面の端から端までが横にどれだけの長さを映すかの半分。
        public float HalfWidth(float aspect)
        {
            var rise = CameraHeight - LookHeight;
            var reach = (float)Math.Sqrt((rise * rise) + (CameraDistance * CameraDistance));
            var halfHeight = reach * (float)Math.Tan(FieldOfView * Math.PI / 360.0);
            return halfHeight * (aspect > 0f && !float.IsInfinity(aspect) ? aspect : 1f);
        }

        // 映す範囲の真ん中の X。区画 (left から right) が映す幅より狭ければ区画の真ん中に止め、広ければ focus を追って区画の端で止める。
        public static float CenterX(float focus, float left, float right, float halfWidth)
        {
            if (right - left <= halfWidth * 2f)
            {
                return (left + right) / 2f;
            }

            return Math.Min(Math.Max(focus, left + halfWidth), right - halfWidth);
        }

        // 刻みの長さによらず同じ速さで寄るよう、指数で寄せる。
        public float Follow(float current, float target, float deltaSeconds)
        {
            if (FollowSharpness <= 0f || !(deltaSeconds > 0f))
            {
                return FollowSharpness <= 0f ? target : current;
            }

            var t = 1f - (float)Math.Exp(-FollowSharpness * deltaSeconds);
            return current + ((target - current) * t);
        }

        private static float Finite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }
    }
}
