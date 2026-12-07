using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class TimeOfDayController : MonoBehaviour
    {
        public const string LogTag = TimeOfDayLog.LogTag;

        [SerializeField, Tooltip("1 日の長さ・開始時刻・止めるか・光のキーフレームの JSON。空ならゲームが差し込んだ読み方 (TuningSource) のもの、それも無ければ Resources/Tuning/time-of-day")]
        private TextAsset _timeOfDayTuning;

        [SerializeField, Tooltip("時刻に合わせて色・強さ・向きを変える光。空なら光には何もせず、時刻だけを進める")]
        private Light _light;

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        private static TimeOfDaySpec _resourcesTuning;

        private TimeOfDaySpec _spec;
        private TimeOfDayClock _clock;
        private TimeOfDayLight? _current;
        private Light _changedLight;
        private Quaternion _originalRotation;
        private Color _originalColor;
        private float _originalIntensity;
        private Color _tint = Color.white;
        private float _intensityScale = 1f;

        // 日付が繰り上がるたびに、繰り上がった後の日付で呼ぶ。1 回の進みで何日も越えたら日ごとに呼ぶ。
        public event Action<int> DayPassed;

        // ゲームの入口のアセットはキットごとに違って core からは見えないので、ゲームが読み方を差し込む。
        // 差し込まないか null を返せば Resources/Tuning/time-of-day を読み、それも無ければ既定の値で続ける。
        public static Func<TimeOfDaySpec> TuningSource { get; set; }

        public static TimeOfDaySpec Tuning => TuningSource?.Invoke() ?? ResourcesTuning;

        public TimeOfDaySpec Spec => _spec ?? (_spec = _timeOfDayTuning != null
            ? Read(_timeOfDayTuning.text, _timeOfDayTuning.name, Tuning)
            : Tuning);

        public TimeOfDayClock Clock => _clock ?? (_clock = new TimeOfDayClock(Spec));

        public float Hours => Clock.Hours;

        public int Day => Clock.Day;

        public bool Paused
        {
            get => Clock.Paused;
            set => Clock.Paused = value;
        }

        public TimeOfDayLight? Current => _current;

        public Color LightTint => _tint;

        public float LightIntensityScale => _intensityScale;

        public TextAsset TimeOfDayTuning
        {
            get => _timeOfDayTuning;
            set
            {
                _timeOfDayTuning = value;
                _spec = null;
                _clock = null;
            }
        }

        public Light TargetLight
        {
            get => _light;
            set
            {
                if (value != _light)
                {
                    RestoreLight();
                }

                _light = value;
                ShowLight();
            }
        }

        private static TimeOfDaySpec ResourcesTuning => _resourcesTuning ?? (_resourcesTuning = LoadFromResources());

        // 時計は新しい Spec の開始時刻と日付 0 からやり直す。
        public void ApplySpec(TimeOfDaySpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _clock = new TimeOfDayClock(spec);
            ShowLight();
        }

        public void SetHours(float hours)
        {
            Clock.SetHours(hours);
            ShowLight();
        }

        public int Advance(float seconds)
        {
            var day = Clock.Day;
            var passed = Clock.Advance(seconds);
            ShowLight();
            for (var i = 1; i <= passed; i++)
            {
                DayPassed?.Invoke(day + i);
            }

            return passed;
        }

        // 同じ光を天候も変えたいときは、光に書かずにここへ掛ける分を渡す。光に書くのも元の値を持つのも時刻の側だけにして、毎フレームの書き合いと戻す値の食い違いを無くすため。
        public void SetLightFilter(Color tint, float intensityScale)
        {
            if (float.IsNaN(intensityScale) || float.IsInfinity(intensityScale) || intensityScale < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(intensityScale), intensityScale, nameof(intensityScale) + " must be a non-negative finite number");
            }

            _tint = tint;
            _intensityScale = intensityScale;

            // 戻した後に掛け直しで書くと、戻した光をまた変えてしまう。
            if (_changedLight != null)
            {
                ShowLight();
            }
        }

        public void ClearLightFilter()
        {
            SetLightFilter(Color.white, 1f);
        }

        public static TimeOfDaySpec Read(string text, string sourceName, TimeOfDaySpec fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            if (text == null)
            {
                return fallback;
            }

            try
            {
                return TimeOfDayJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                Debug.LogError(TimeOfDayLog.TuningRejected(e.Message));
                return fallback;
            }
        }

        public static void ReloadTuning()
        {
            _resourcesTuning = null;
        }

        // 次のシーンや同じシーンでの次の試合に、この時刻の光を残さない。
        public void RestoreLight()
        {
            if (_changedLight != null)
            {
                _changedLight.transform.rotation = _originalRotation;
                _changedLight.color = _originalColor;
                _changedLight.intensity = _originalIntensity;
            }

            _changedLight = null;
            _current = null;
        }

        private void Start()
        {
            ShowLight();
        }

        // 拡大縮小した時間で進めるのは、ポーズ (timeScale 0) やスローの間は時刻も止めて遅らせるため。
        private void Update()
        {
            Advance(Time.deltaTime);
        }

        private void OnDestroy()
        {
            RestoreLight();
        }

        private static TimeOfDaySpec LoadFromResources()
        {
            var asset = Resources.Load<TextAsset>(TimeOfDayJson.ResourcePath);
            if (asset == null)
            {
                return TimeOfDaySpec.Default;
            }

            var text = asset.text;
            Resources.UnloadAsset(asset);
            return Read(text, "Resources/" + TimeOfDayJson.ResourcePath + ".json", TimeOfDaySpec.Default);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ReloadTuning();
        }

        private void ShowLight()
        {
            if (_light == null)
            {
                return;
            }

            if (_changedLight != _light)
            {
                _changedLight = _light;
                _originalRotation = _light.transform.rotation;
                _originalColor = _light.color;
                _originalIntensity = _light.intensity;
            }

            var shown = Spec.LightAt(Clock.Hours);
            _current = shown;
            _light.transform.rotation = Quaternion.Euler(shown.PitchDegrees, shown.YawDegrees, 0f);
            _light.color = new Color(shown.Color.R, shown.Color.G, shown.Color.B) * _tint;
            _light.intensity = shown.Intensity * _intensityScale;
        }
    }
}
