using System;
using GameKit.Core;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace GameKit.Runtime
{
    // 見ている点 (マップの座標)・向き・離れ具合を持ち、平行移動・回転・拡大縮小を受けて Camera に書く。
    // Camera を持たずに値だけを動かすのは、EditMode のテストから速さと範囲を確かめるため。
    public sealed class OverheadCamera
    {
        public OverheadCamera(OverheadCameraSpec spec, MapFrame frame, MapPoint focus)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Frame = frame;
            Distance = spec.StartDistance;
            Focus = Clamp(focus);
        }

        public OverheadCameraSpec Spec { get; }

        public MapFrame Frame { get; }

        public MapPoint Focus { get; private set; }

        // 真上から見て時計回りの度。0 で地図の上 (rows の 1 行目) を奥に見る。
        public float Yaw { get; private set; }

        public float Distance { get; private set; }

        // 画面の端の pixels の内にあるカーソルが指す向き。x が右、y が上 (画面の奥) で、端に触れていなければ 0。
        public static Vector2 EdgePan(Vector2 pointer, Vector2 screenSize, float pixels)
        {
            if (!(pixels > 0f))
            {
                return Vector2.zero;
            }

            var x = pointer.x <= pixels ? -1f : pointer.x >= screenSize.x - pixels ? 1f : 0f;
            var y = pointer.y <= pixels ? -1f : pointer.y >= screenSize.y - pixels ? 1f : 0f;
            return new Vector2(x, y);
        }

        // 調整値の幅で画面の端を見る。
        public Vector2 EdgePan(Vector2 pointer, Vector2 screenSize)
        {
            return EdgePan(pointer, screenSize, Spec.EdgePanPixels);
        }

        // pan は画面の向き (x が右、y が奥) で、長さ 1 を超えれば 1 にそろえる。rotate は正で時計回り、zoom は正で近づく。
        public void Step(Vector2 pan, float rotate, float zoom, float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (pan.sqrMagnitude > 1f)
            {
                pan = pan.normalized;
            }

            Yaw = Mathf.Repeat(Yaw + (Finite(rotate) * Spec.RotateSpeed * deltaSeconds), 360f);
            Distance = Mathf.Clamp(Distance - (Finite(zoom) * Spec.ZoomStep), Spec.MinDistance, Spec.MaxDistance);

            var forward = Forward();
            var right = new Vector3(forward.z, 0f, -forward.x);
            var world = ((right * pan.x) + (forward * pan.y)) * (Spec.PanSpeed * deltaSeconds);

            // ワールドの +z はマップの -Y なので、z を反転してマップの座標に直す。
            Focus = Clamp(new MapPoint(Focus.X + world.x, Focus.Y - world.z));
        }

        public void LookAt(MapPoint point)
        {
            Focus = Clamp(point);
        }

        public void Apply(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            var pitch = Spec.Pitch * Mathf.Deg2Rad;
            var target = Frame.ToWorld(Focus);
            var back = -Forward() * (Mathf.Cos(pitch) * Distance);
            camera.transform.position = target + back + (Vector3.up * (Mathf.Sin(pitch) * Distance));
            // pitch が 90 だと向きが Vector3.up と重なり Yaw が効かなくなるので、回転を直に作る。
            camera.transform.rotation = Quaternion.Euler(Spec.Pitch, Yaw, 0f);
        }

        private static float Finite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        private Vector3 Forward()
        {
            var yaw = Yaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        }

        private MapPoint Clamp(MapPoint point)
        {
            var margin = Spec.BoundsMargin;
            return new MapPoint(
                Mathf.Clamp(point.X, -margin, Frame.Width + margin),
                Mathf.Clamp(point.Y, -margin, Frame.Height + margin));
        }
    }
}
