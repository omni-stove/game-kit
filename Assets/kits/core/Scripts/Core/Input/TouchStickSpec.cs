using System;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class TouchStickSpec
    {
        public const float DefaultRadius = 0.12f;

        // 指を置いただけの小さなずれで歩き出さない大きさ。Input System のスティックの既定 (0.125) に近づける。
        public const float DefaultDeadzone = 0.1f;

        public TouchStickSpec(string id, string action, float x, float y, float radius = DefaultRadius, float deadzone = DefaultDeadzone, string controlPath = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Action = SpecLists.Id(action, nameof(action));
            Area = new TouchArea(x, y, radius);

            // 1 にすると倒しきっても 0 しか出ず、出力を広げ直す割り算も 0 で割ることになる。
            if (!(deadzone >= 0f && deadzone < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(deadzone), deadzone, "deadzone must be at least 0 and less than 1");
            }

            Deadzone = deadzone;
            ControlPath = TouchControlPath.Optional(controlPath, nameof(controlPath));
        }

        public string Id { get; }

        public string Action { get; }

        public TouchArea Area { get; }

        public float Deadzone { get; }

        // 空なら Action の割り当てからパッドのスティックを探す。
        public string ControlPath { get; }

        // 中心からのずれ (px) を -1〜1 のスティックの値にする。不感帯の外から縁までを 0〜1 に広げ直し、不感帯の縁で値が跳ばないようにする。
        public Vector2 Output(Vector2 offsetPixels, float radiusPixels)
        {
            SpecGuard.PositiveFinite(radiusPixels, nameof(radiusPixels));
            if (!TouchArea.IsFinite(offsetPixels))
            {
                return Vector2.Zero;
            }

            var normalized = offsetPixels / radiusPixels;
            var length = normalized.Length();
            if (length <= Deadzone)
            {
                return Vector2.Zero;
            }

            var magnitude = (Math.Min(length, 1f) - Deadzone) / (1f - Deadzone);
            return normalized / length * magnitude;
        }

        // つまみの絵を置くずれ (px)。不感帯は掛けず、指の位置を縁で止めるだけにする。
        public static Vector2 KnobOffset(Vector2 offsetPixels, float radiusPixels)
        {
            SpecGuard.PositiveFinite(radiusPixels, nameof(radiusPixels));
            if (!TouchArea.IsFinite(offsetPixels))
            {
                return Vector2.Zero;
            }

            var length = offsetPixels.Length();
            return length <= radiusPixels ? offsetPixels : offsetPixels / length * radiusPixels;
        }
    }
}
