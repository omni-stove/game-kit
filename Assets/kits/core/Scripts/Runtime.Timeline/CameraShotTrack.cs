using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace GameKit.Runtime.Timeline
{
    [TrackColor(0.85f, 0.55f, 0.2f)]
    [TrackClipType(typeof(CameraShotClip))]
    [TrackBindingType(typeof(Camera))]
    public sealed class CameraShotTrack : TrackAsset
    {
        // Transform と Camera の直列化された欄の名前で、Edit Mode のプレビューを止めたときに Timeline がこの値へ戻す。
        public const string LocalPositionProperty = "m_LocalPosition";
        public const string LocalRotationProperty = "m_LocalRotation";
        public const string FieldOfViewProperty = "field of view";

        private static AccessibilitySettings _accessibility = AccessibilitySettings.Default;

        // トラックはアセットで、どのゲームの設定かを持てないので、ゲームが今の設定を渡す。次にグラフを作る (再生を始める) ときから効く。
        public static AccessibilitySettings Accessibility
        {
            get => _accessibility;
            set => _accessibility = value ?? throw new ArgumentNullException(nameof(value));
        }

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            foreach (var clip in GetClips())
            {
                if (clip.asset is CameraShotClip shot)
                {
                    // 次のクリップへ移る重なりの間は動きを止めるので、動きの秒数は長さから重なりを除いたものにする。
                    var motionSeconds = Math.Max(0d, clip.duration - clip.mixOutDuration);
                    shot.SetTiming(motionSeconds, clip.clipIn, clip.timeScale > 0d ? clip.timeScale : 1d);
                }
            }

            var playable = ScriptPlayable<CameraShotMixer>.Create(graph, inputCount);
            var mixer = playable.GetBehaviour();
            mixer.MotionScale = _accessibility.MotionScale;
            mixer.OwnerName = go != null ? go.name : string.Empty;
            return playable;
        }

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            var camera = director != null ? director.GetGenericBinding(this) as Camera : null;
            if (camera != null)
            {
                var target = camera.gameObject;
                driver.AddFromName<Transform>(target, LocalPositionProperty);
                driver.AddFromName<Transform>(target, LocalRotationProperty);
                driver.AddFromName<Camera>(target, FieldOfViewProperty);
            }

            base.GatherProperties(director, driver);
        }

        // Domain Reload を切った Editor で、前の Play の設定が次の Play に残らないようにする。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _accessibility = AccessibilitySettings.Default;
        }
    }
}
