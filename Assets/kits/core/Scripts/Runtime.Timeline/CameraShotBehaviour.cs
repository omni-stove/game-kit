using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Playables;

namespace GameKit.Runtime.Timeline
{
    // 姿勢はここで計算せず、CameraShotMixer が重みと合わせて計算する。ここはクリップの欄から作った CameraShot を持つだけにする。
    public sealed class CameraShotBehaviour : PlayableBehaviour
    {
        // CameraShot は 0 秒を断るので、クリップの全体が重なりで動きの秒数が残らないときはこれだけ与えて、頭から終わりの姿勢にする。
        public const double MinMotionSeconds = 1e-3;

        private CameraShot _shot;
        private int _builtRevision;
        private double _builtSeconds;
        private bool _built;

        public CameraShotClip Clip { get; set; }

        // 作れなかったら false を返す。理由のログは欄か長さが変わるまで 1 度だけ出す。
        public bool TryGetShot(Playable playable, out CameraShot shot, out float localSeconds)
        {
            shot = null;
            localSeconds = 0f;
            var clip = Clip;
            if (clip == null)
            {
                return false;
            }

            var seconds = MotionSecondsOf(clip, playable);
            if (!_built || _builtRevision != clip.Revision || _builtSeconds != seconds)
            {
                _built = true;
                _builtRevision = clip.Revision;
                _builtSeconds = seconds;
                _shot = clip.CreateShot((float)seconds, out var error);
                if (_shot == null)
                {
                    Debug.LogError(CameraShotTimelineLog.ClipRefused(clip.name, error), clip);
                }
            }

            if (_shot == null)
            {
                return false;
            }

            shot = _shot;
            localSeconds = (float)((playable.GetTime() - clip.ClipIn) / clip.TimeScale);
            return true;
        }

        // CameraShotTrack を通らずに作られたクリップは長さを知らないので、Playable の長さを動きの秒数にする。
        private static double MotionSecondsOf(CameraShotClip clip, Playable playable)
        {
            var seconds = clip.MotionSeconds;
            if (!(seconds > 0d))
            {
                var duration = playable.GetDuration();
                // 長さを決めていない Playable は double.MaxValue を返し、float にすると無限になって CameraShot に断られる。
                seconds = duration > 0d && duration < float.MaxValue ? duration : 0d;
            }

            return Math.Max(MinMotionSeconds, seconds);
        }
    }
}
