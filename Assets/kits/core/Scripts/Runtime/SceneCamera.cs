using UnityEngine;

namespace GameKit.Runtime
{
    // キットやサンプルの起動役が、シーンにカメラを置かなくても遊べるよう、映すカメラを 1 つにそろえる。
    public static class SceneCamera
    {
        public const string DefaultObjectName = "Camera";

        // 配線したカメラがあればそれを手を加えずに返し、無ければ MainCamera のタグのカメラを使い、それも無ければ作る。
        // withListener を立てると、配線していないカメラに AudioListener が無ければ足す。配線したカメラに足さないのは、聞き手を別に置いたシーンで 2 つにしないため。
        public static Camera Ensure(Camera wired, bool withListener = false, string objectName = DefaultObjectName)
        {
            if (wired != null)
            {
                return wired;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                camera = new GameObject(string.IsNullOrEmpty(objectName) ? DefaultObjectName : objectName).AddComponent<Camera>();
            }

            if (withListener && camera.GetComponent<AudioListener>() == null)
            {
                camera.gameObject.AddComponent<AudioListener>();
            }

            return camera;
        }
    }
}
