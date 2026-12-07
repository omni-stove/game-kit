using System;
using Brawler.Core;
using GameKit.Core;
using UnityEngine;

namespace Brawler.Runtime
{
    // 道の手前 (-Z) の少し上から、道の奥行きの真ん中を斜めに見下ろす透視カメラの値を出す。追って置くのは core の CameraRig が受け持つ。
    public static class BeltCamera
    {
        // 追う先の X。区画で止まっている間は区画 (Game.MinX から MaxX) の中だけを、抜けた後は次の区画の方へ流す。
        public static float TargetX(Game game, ViewSpec view, float aspect)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            return CameraBounds.Center(game.PlayerFighter.X, game.MinX, game.MaxX, view.HalfWidth(aspect));
        }

        // CameraRig に追わせる点。道の奥行きの真ん中の、見る高さにある。
        public static Vector3 Focus(float x, ViewSpec view, float laneDepth)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            return new Vector3(x, view.LookHeight, laneDepth / 2f);
        }

        // CameraRig の Offset に入れる、追う点からカメラへのずれ。
        public static Vector3 Offset(ViewSpec view)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            return new Vector3(0f, view.CameraHeight - view.LookHeight, -view.CameraDistance);
        }

        // 透視と視野角と描く奥行きを合わせる。
        public static void Lens(Camera camera, ViewSpec view)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            camera.orthographic = false;
            camera.fieldOfView = view.FieldOfView;
            camera.nearClipPlane = view.NearClip;
            camera.farClipPlane = view.FarClip;
        }

        // CameraRig を待たずにすぐ置く。Play の前にシーンを組むときは CameraRig が動かないので、ここで同じ置き場所にする。
        public static void Frame(Camera camera, ViewSpec view, float x, float laneDepth)
        {
            Lens(camera, view);
            var focus = Focus(x, view, laneDepth);
            var offset = Offset(view);
            camera.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset, Vector3.up));
        }
    }
}
