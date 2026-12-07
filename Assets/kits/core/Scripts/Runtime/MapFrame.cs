using System;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace GameKit.Runtime
{
    // マップの座標 (マスの幅を 1 とし、Y が rows の下へ増える) とワールドの座標の行き来。
    // rows の 1 行目を奥 (+z) にするのは、地図のデータの見た目と、回していないカメラから見た地図の向きをそろえるため。
    public readonly struct MapFrame
    {
        public MapFrame(int width, int height)
        {
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "width must be at least 1");
            }

            if (height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be at least 1");
            }

            Width = width;
            Height = height;
        }

        public int Width { get; }

        public int Height { get; }

        public Vector3 ToWorld(MapPoint point, float y = 0f)
        {
            return new Vector3(point.X, y, Height - point.Y);
        }

        public MapPoint ToMap(Vector3 world)
        {
            return new MapPoint(world.x, Height - world.z);
        }

        // 画面の点から地面 (y = 0) へ下ろした点。地面を向いていなければ false。
        // 当たり (Collider) を使わないのは、ユニットと建物の位置の正本を試合の 1 か所にするため。
        public bool TryPointAt(Camera camera, Vector2 screenPoint, out MapPoint point)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            var ray = camera.ScreenPointToRay(new Vector3(screenPoint.x, screenPoint.y, 0f));
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (!ground.Raycast(ray, out var distance))
            {
                point = default;
                return false;
            }

            point = ToMap(ray.GetPoint(distance));
            return true;
        }
    }
}
