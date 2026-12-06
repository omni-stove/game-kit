using System;
using UnityEngine;

namespace Platformer.Runtime
{
    // 部屋を XY 平面に置き、-Z から正射影で横から映す。部屋は 1 つずつ原点に組み直すので、部屋の端で止めれば部屋をまたいだときに次の部屋へ移る。
    public static class SideCamera
    {
        public const float Distance = 10f;
        public const float NearClip = 0.1f;

        // 映す範囲 (view) の真ん中。部屋が映す範囲より短い軸は部屋の真ん中に置き、長い軸は focus を追って部屋の端で止める。
        public static Vector2 Center(Vector2 focus, Vector2 room, Vector2 view)
        {
            return new Vector2(Axis(focus.x, room.x, view.x), Axis(focus.y, room.y, view.y));
        }

        // 画面の縦横比はウィンドウで変わるので毎フレーム呼ぶ。
        public static void Frame(Camera camera, Vector2 focus, Vector2 room, float height)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (!(height > 0f) || float.IsInfinity(height))
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be positive and finite");
            }

            var aspect = camera.aspect > 0f ? camera.aspect : 1f;
            camera.orthographic = true;
            camera.orthographicSize = height / 2f;
            camera.nearClipPlane = NearClip;
            camera.farClipPlane = Distance * 2f;
            var center = Center(focus, room, new Vector2(height * aspect, height));
            camera.transform.SetPositionAndRotation(new Vector3(center.x, center.y, -Distance), Quaternion.identity);
        }

        private static float Axis(float focus, float length, float view)
        {
            if (length <= view)
            {
                return length / 2f;
            }

            var half = view / 2f;
            return Mathf.Clamp(focus, half, length - half);
        }
    }
}
