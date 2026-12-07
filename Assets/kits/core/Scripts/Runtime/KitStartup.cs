using System;
using GameKit.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    // キットの起動役 (Bootstrap) が Awake で毎回する用意。入力の定義を読んで、読めなければ KitLog の文言で知らせ、効果音の鳴らし口とカメラをそろえる。
    public static class KitStartup
    {
        // input が無いか、load が FormatException か ArgumentException で断ったら、ログに出して false を返す。
        // resourcePath は Resources の下の拡張子を除いたパスで、input が無いときに作り手が置く場所として示す。
        public static bool TryLoadControls<TControls>(
            TextAsset input, string logTag, string resourcePath, Func<string, TControls> load, out TControls controls, Object context = null)
            where TControls : class
        {
            if (logTag == null)
            {
                throw new ArgumentNullException(nameof(logTag));
            }

            if (load == null)
            {
                throw new ArgumentNullException(nameof(load));
            }

            controls = null;
            if (input == null)
            {
                Debug.LogError(KitLog.InputMissing(logTag, resourcePath), context);
                return false;
            }

            try
            {
                controls = load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(KitLog.InputRejected(logTag, input.name, e.Message), context);
                return false;
            }

            if (controls == null)
            {
                Debug.LogError(KitLog.InputRejected(logTag, input.name, "nothing was read"), context);
                return false;
            }

            return true;
        }

        // host に AudioSource があればそれを使い、無ければ 2D で鳴らす AudioSource を足す。置いてあるものの設定を替えないのは、作り手がシーンで決めた鳴らし方を残すため。
        public static AudioSource EnsureAudio(GameObject host)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            var audio = host.GetComponent<AudioSource>();
            if (audio != null)
            {
                return audio;
            }

            audio = host.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            return audio;
        }

        // 配線したカメラか MainCamera のタグのカメラを使い、どちらも無ければ作る。作ったときだけ created に渡し、キットが映し方 (背景の色など) を決められるようにする。
        public static Camera EnsureCamera(Camera wired, Action<Camera> created = null)
        {
            if (wired != null)
            {
                return wired;
            }

            var main = Camera.main;
            if (main != null)
            {
                return main;
            }

            var camera = SceneCamera.Ensure(null);
            created?.Invoke(camera);
            return camera;
        }
    }
}
