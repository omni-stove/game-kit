using System;
using Brawler.Core;
using GameKit.Core;
using UnityEngine;

namespace Brawler.Runtime
{
    // 道の手前 (-Z) の少し上から、道の奥行きの真ん中を斜めに見下ろす透視カメラ。左右だけを動かす。
    public static class BeltCamera
    {
        public const float NearClip = 0.1f;
        public const float FarClip = 200f;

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

        // 画面の縦横比はウィンドウで変わるので毎フレーム呼ぶ。
        public static void Frame(Camera camera, ViewSpec view, float x, float laneDepth)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            var middle = laneDepth / 2f;
            camera.orthographic = false;
            camera.fieldOfView = view.FieldOfView;
            camera.nearClipPlane = NearClip;
            camera.farClipPlane = FarClip;
            var position = new Vector3(x, view.CameraHeight, middle - view.CameraDistance);
            var focus = new Vector3(x, view.LookHeight, middle);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, Vector3.up));
        }
    }
}
