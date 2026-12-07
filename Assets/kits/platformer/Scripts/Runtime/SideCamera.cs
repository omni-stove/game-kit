using System;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Platformer.Runtime
{
    // 部屋を XY 平面に置き、-Z から正射影で横から映すための値を出す。追って置くのは core の CameraRig が受け持つ。
    // 部屋は 1 つずつ原点に組み直すので、部屋の端で止めれば部屋をまたいだときに次の部屋へ移る。
    public static class SideCamera
    {
        public const float NearClip = 0.1f;

        // 映す範囲 (view) の真ん中。部屋が映す範囲より短い軸は部屋の真ん中に置き、長い軸は focus を追って部屋の端で止める。
        public static Vector2 Center(Vector2 focus, Vector2 room, Vector2 view)
        {
            return CameraBounds.Center(focus.ToNumerics(), System.Numerics.Vector2.Zero, room.ToNumerics(), (view / 2f).ToNumerics()).ToUnity();
        }

        // CameraRig に追わせる点。部屋の面 (z = 0) の上の、映す範囲の真ん中。aspect が 0 以下なら 1 として扱う。
        public static Vector3 Focus(Vector2 focus, Vector2 room, float height, float aspect)
        {
            RequirePositive(height, nameof(height));
            var wide = aspect > 0f ? aspect : 1f;
            var center = Center(focus, room, new Vector2(height * wide, height));
            return new Vector3(center.x, center.y, 0f);
        }

        // CameraRig の Offset に入れる、追う点からカメラへのずれ。
        public static Vector3 Offset(float distance)
        {
            RequirePositive(distance, nameof(distance));
            return new Vector3(0f, 0f, -distance);
        }

        // 正射影の大きさと描く奥行きを合わせる。部屋の面から distance だけ手前に置くので、その奥にも同じだけ描く。
        public static void Lens(Camera camera, float height, float distance)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            RequirePositive(height, nameof(height));
            RequirePositive(distance, nameof(distance));
            camera.orthographic = true;
            camera.orthographicSize = height / 2f;
            camera.nearClipPlane = NearClip;
            camera.farClipPlane = distance * 2f;
        }

        // CameraRig を待たずにすぐ置く。Play の前にシーンを組むときは CameraRig が動かないので、ここで同じ置き場所にする。
        public static void Frame(Camera camera, Vector2 focus, Vector2 room, float height, float distance)
        {
            Lens(camera, height, distance);
            var at = Focus(focus, room, height, camera.aspect) + Offset(distance);
            camera.transform.SetPositionAndRotation(at, Quaternion.identity);
        }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be positive and finite");
            }
        }
    }
}
