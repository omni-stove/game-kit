using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class WeatherController : MonoBehaviour
    {
        public const string LogTag = WeatherLog.LogTag;

        public const string SunName = "WeatherSun";

        public const string RainName = "WeatherRain";

        public const float DefaultLightYawDegrees = 30f;

        public const float DefaultMaxRainPerSecond = 4000f;

        public const float DefaultMaxWindTiltDegrees = 25f;

        public const float DefaultRainVolume = 0.6f;

        public const float DefaultRainLightScale = 0.5f;

        [Header("ルール")]
        // 型を ScriptableObject にするのは、ジャンルのキットのルールのアセット (IWeatherRules を持つもの) を core から名指しせずに配線するため。
        [SerializeField, Tooltip("オフラインで天候と時刻の Id を読む対戦ルール (IWeatherRules を持つアセット)。オンラインではサーバーから届いたルールの Id で選び直す")]
        private ScriptableObject _rules;

        [SerializeField, Tooltip("ルールが天候を選ばないときの、このマップの天候の Id。空なら天候の一覧の既定")]
        private string _mapWeatherId = string.Empty;

        [SerializeField, Tooltip("ルールが時刻を選ばないときの、このマップの時刻の Id。空なら選んだ天候の組の時刻")]
        private string _mapTimeOfDayId = string.Empty;

        [SerializeField, Tooltip("天候と時刻の組の JSON。空ならゲームが差し込んだ読み方 (TuningSource) のもの、それも無ければ Resources/Tuning/weather")]
        private TextAsset _weatherTuning;

        [Header("光")]
        [SerializeField, Tooltip("太陽 (夜は月) として向きと色を変える平行光源。空なら RenderSettings.sun、それも無ければ作る")]
        private Light _sun;

        [SerializeField, Tooltip("光の水平の向き (度)")]
        private float _lightYawDegrees = DefaultLightYawDegrees;

        [SerializeField, Tooltip("光の色と強さを、選んだ時刻でキーフレームから引く時刻の進め役。空ならゲームが差し込んだ読み方 (TimeOfDayController.TuningSource) のもの、それも無ければ Resources/Tuning/time-of-day。この光と同じ光を動かしていれば、光の向きと色は時刻に任せ、雨の暗さだけを掛ける")]
        private TimeOfDayController _timeOfDay;

        [SerializeField, Range(0f, 1f), Tooltip("雨の強さ 1 で光の強さに掛ける値。雨が弱ければ 1 との間を取る")]
        private float _rainLightScale = DefaultRainLightScale;

        [Header("雨")]
        [SerializeField, Tooltip("雨の ParticleSystem を持つプレハブ。カメラに付いて動く。空なら簡単な雨を作る")]
        private GameObject _rainPrefab;

        [SerializeField, Tooltip("雨を周りに降らせるカメラ。空なら Camera.main")]
        private Camera _rainCamera;

        [SerializeField, Min(0f), Tooltip("作る雨の、雨の強さ 1 での 1 秒あたりの粒の数。プレハブを配線したらプレハブの数に強さを掛ける")]
        private float _maxRainPerSecond = DefaultMaxRainPerSecond;

        [SerializeField, Min(0f), Tooltip("風の強さ 1 で雨を傾ける角度 (度)")]
        private float _maxWindTiltDegrees = DefaultMaxWindTiltDegrees;

        [SerializeField, Tooltip("雨の間ずっと鳴らす音。空なら鳴らさない")]
        private AudioClip _rainLoop;

        [SerializeField, Range(0f, 1f), Tooltip("雨の強さ 1 での雨の音量")]
        private float _rainVolume = DefaultRainVolume;

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        private static WeatherSpec _resourcesTuning;

        private IWeatherRules _codeRules;
        private bool _wrongRulesWarned;
        private WeatherSpec _spec;
        private WeatherChoice? _current;
        private string _requestedWeatherId;
        private string _requestedTimeOfDayId;
        private SceneLook _original;
        private bool _captured;
        private Light _builtSun;
        private TimeOfDayController _filteredTimeOfDay;
        private GameObject _rain;
        private ParticleSystem _builtRain;
        private ParticleSystem[] _rainSystems;
        private float[] _rainBaseRates;
        private AudioSource _rainSound;

        // ゲームの入口のアセットはキットごとに違って core からは見えないので、ゲームが読み方を差し込む。
        // 差し込まないか null を返せば Resources/Tuning/weather を読み、それも無ければ既定の組で続ける。
        public static Func<WeatherSpec> TuningSource { get; set; }

        public static WeatherSpec Tuning => TuningSource?.Invoke() ?? ResourcesTuning;

        public WeatherSpec Spec => _spec ?? (_spec = _weatherTuning != null
            ? Read(_weatherTuning.text, _weatherTuning.name, Tuning)
            : Tuning);

        public WeatherChoice? Current => _current;

        public TextAsset WeatherTuning
        {
            get => _weatherTuning;
            set
            {
                _weatherTuning = value;
                _spec = null;
            }
        }

        public IWeatherRules Rules
        {
            get => _rules != null ? _rules as IWeatherRules : _codeRules;
            set
            {
                // アセットのルールはシーンに残すため直列化する欄へ、コードで作ったルールはこの実行の間だけ持つ。
                _rules = value as ScriptableObject;
                _codeRules = _rules == null ? value : null;
                _wrongRulesWarned = false;
            }
        }

        private static WeatherSpec ResourcesTuning => _resourcesTuning ?? (_resourcesTuning = LoadFromResources());

        public string MapWeatherId
        {
            get => _mapWeatherId;
            set => _mapWeatherId = value ?? string.Empty;
        }

        public string MapTimeOfDayId
        {
            get => _mapTimeOfDayId;
            set => _mapTimeOfDayId = value ?? string.Empty;
        }

        public Light Sun
        {
            get => _sun;
            set => _sun = value;
        }

        public TimeOfDayController TimeOfDay
        {
            get => _timeOfDay;
            set => _timeOfDay = value;
        }

        public float RainLightScale
        {
            get => _rainLightScale;
            set => _rainLightScale = Mathf.Clamp01(value);
        }

        public TimeOfDaySpec LightSpec => _timeOfDay != null ? _timeOfDay.Spec : TimeOfDayController.Tuning;

        public GameObject RainPrefab
        {
            get => _rainPrefab;
            set => _rainPrefab = value;
        }

        public Camera RainCamera
        {
            get => _rainCamera;
            set => _rainCamera = value;
        }

        public Camera RainCameraToUse => _rainCamera != null ? _rainCamera : Camera.main;

        public AudioClip RainLoop
        {
            get => _rainLoop;
            set => _rainLoop = value;
        }

        public Light AppliedLight => _sun != null ? _sun : _builtSun != null ? _builtSun : RenderSettings.sun;

        public GameObject RainObject => _rain;

        public AudioSource RainSound => _rainSound;

        public void ApplySpec(WeatherSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (_current.HasValue)
            {
                _current = null;
                Select(_requestedWeatherId, _requestedTimeOfDayId);
            }
        }

        public WeatherChoice SelectFromRules()
        {
            if (_current.HasValue)
            {
                return _current.Value;
            }

            var rules = Rules;
            if (rules == null && _rules != null && !_wrongRulesWarned)
            {
                _wrongRulesWarned = true;
                Debug.LogWarning(WeatherLog.NotWeatherRules(_rules.name, _rules.GetType().Name), this);
            }

            return Select(rules != null ? rules.WeatherId : null, rules != null ? rules.TimeOfDayId : null);
        }

        public static WeatherSpec Read(string text, string sourceName, WeatherSpec fallback)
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
                return WeatherJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                Debug.LogError(WeatherLog.TuningRejected(e.Message));
                return fallback;
            }
        }

        public static void ReloadTuning()
        {
            _resourcesTuning = null;
        }

        public WeatherChoice Select(string weatherId, string timeOfDayId)
        {
            var choice = WeatherChoice.Choose(Spec, weatherId, timeOfDayId, _mapWeatherId, _mapTimeOfDayId);
            _requestedWeatherId = weatherId;
            _requestedTimeOfDayId = timeOfDayId;
            if (_current.HasValue && _current.Value.Equals(choice))
            {
                return choice;
            }

            WarnIfUnknown(WeatherLog.WeatherIdItem, weatherId, choice.WeatherFromRules, choice.Weather.Id);
            WarnIfUnknown(WeatherLog.TimeOfDayIdItem, timeOfDayId, choice.TimeOfDayFromRules, choice.TimeOfDay.Id);
            _current = choice;
            Show(choice);
            Debug.Log(WeatherLog.Applied(choice.WeatherFromRules || choice.TimeOfDayFromRules ? WeatherLog.RulesSource : WeatherLog.MapSource, choice, weatherId, timeOfDayId), this);
            return choice;
        }

        // 次のシーンや同じシーンでの次の試合に、この試合の空を残さない。
        public void RestoreScene()
        {
            if (_rain != null)
            {
                _rain.SetActive(false);
            }

            if (_captured)
            {
                _original.Restore();
                _captured = false;
            }

            ReleaseTimeOfDay();
            _current = null;
        }

        private void Start()
        {
            SelectFromRules();
        }

        // 雨は広い範囲に降らせる代わりに、見ている所の周りにだけ降らせる。
        private void LateUpdate()
        {
            if (_rain == null || !_rain.activeSelf)
            {
                return;
            }

            var camera = RainCameraToUse;
            if (camera != null)
            {
                _rain.transform.position = camera.transform.position;
            }
        }

        private void OnDestroy()
        {
            RestoreScene();
        }

        private static WeatherSpec LoadFromResources()
        {
            var asset = Resources.Load<TextAsset>(WeatherJson.ResourcePath);
            if (asset == null)
            {
                return WeatherSpec.Default;
            }

            var text = asset.text;
            Resources.UnloadAsset(asset);
            return Read(text, "Resources/" + WeatherJson.ResourcePath + ".json", WeatherSpec.Default);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ReloadTuning();
        }

        private void WarnIfUnknown(string item, string id, bool found, string fallback)
        {
            if (!found && !WeatherChoice.IsUnset(id))
            {
                Debug.LogWarning(WeatherLog.UnknownId(item, id.Trim(), fallback), this);
            }
        }

        private void Show(WeatherChoice choice)
        {
            var light = LightToUse();
            var timeOfDay = _timeOfDay != null && _timeOfDay.TargetLight == light ? _timeOfDay : null;
            if (!_captured)
            {
                // 時刻と同じ光の元の値は時刻の側が持つので、こちらでも持つと戻す値が二重になる。
                _original = SceneLook.Capture(light == _builtSun || timeOfDay != null ? null : light);
                _captured = true;
            }

            var scale = Mathf.Lerp(1f, _rainLightScale, choice.RainIntensity);
            if (timeOfDay != null)
            {
                if (_filteredTimeOfDay != timeOfDay)
                {
                    ReleaseTimeOfDay();
                }

                _filteredTimeOfDay = timeOfDay;
                timeOfDay.SetLightFilter(Color.white, scale);
            }
            else
            {
                ReleaseTimeOfDay();
                var shown = LightSpec.LightAt(choice.TimeOfDayHours);
                light.transform.rotation = Quaternion.Euler(choice.LightPitchDegrees, _lightYawDegrees, 0f);
                light.color = ToColor(shown.Color);
                light.intensity = shown.Intensity * scale;
            }

            RenderSettings.sun = light;

            // 空の映り込みのままだと夜でも昼の明るさが残るので、時刻の色で一様に照らす。
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ToColor(choice.AmbientColor);

            RenderSettings.fog = choice.FogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = choice.FogDensity;
            RenderSettings.fogColor = ToColor(choice.FogColor);

            ShowRain(choice);
        }

        private void ReleaseTimeOfDay()
        {
            if (_filteredTimeOfDay != null)
            {
                _filteredTimeOfDay.ClearLightFilter();
            }

            _filteredTimeOfDay = null;
        }

        private Light LightToUse()
        {
            if (_sun != null)
            {
                return _sun;
            }

            if (_builtSun != null)
            {
                return _builtSun;
            }

            if (RenderSettings.sun != null && RenderSettings.sun.type == LightType.Directional)
            {
                _sun = RenderSettings.sun;
                return _sun;
            }

            var sun = new GameObject(SunName);
            sun.transform.SetParent(transform, false);
            _builtSun = sun.AddComponent<Light>();
            _builtSun.type = LightType.Directional;
            _builtSun.shadows = LightShadows.Soft;
            return _builtSun;
        }

        private void ShowRain(WeatherChoice choice)
        {
            var intensity = choice.RainIntensity;
            if (intensity <= 0f)
            {
                if (_rain != null)
                {
                    _rain.SetActive(false);
                }

                return;
            }

            if (_rain == null)
            {
                BuildRain();
            }

            // 作った雨は Select のたびに形を合わせ直すのは、試合の途中で ApplySpec が雨の高さや広さを変えても前の形を残さないため。
            if (_builtRain != null)
            {
                ShapeDefaultRain(_builtRain, Spec);
            }

            _rain.SetActive(true);
            _rain.transform.rotation = Quaternion.Euler(0f, _lightYawDegrees, choice.WindStrength * _maxWindTiltDegrees);
            for (var i = 0; i < _rainSystems.Length; i++)
            {
                var emission = _rainSystems[i].emission;
                emission.rateOverTimeMultiplier = _rainBaseRates[i] * intensity;
                if (!_rainSystems[i].isPlaying)
                {
                    _rainSystems[i].Play();
                }
            }

            if (_rainSound != null)
            {
                _rainSound.volume = _rainVolume * intensity;
                if (!_rainSound.isPlaying)
                {
                    _rainSound.Play();
                }
            }
        }

        private void BuildRain()
        {
            _rain = _rainPrefab != null ? Instantiate(_rainPrefab, transform, false) : BuildDefaultRain();
            _rain.name = RainName;
            _rainSystems = _rain.GetComponentsInChildren<ParticleSystem>(true);
            _rainBaseRates = new float[_rainSystems.Length];
            for (var i = 0; i < _rainSystems.Length; i++)
            {
                _rainBaseRates[i] = _rainSystems[i].emission.rateOverTimeMultiplier;
            }

            if (_rainLoop != null)
            {
                _rainSound = _rain.AddComponent<AudioSource>();
                _rainSound.clip = _rainLoop;
                _rainSound.loop = true;
                _rainSound.playOnAwake = false;
                _rainSound.spatialBlend = 0f;
            }
        }

        private GameObject BuildDefaultRain()
        {
            var rain = new GameObject(RainName);
            rain.transform.SetParent(transform, false);
            var particles = rain.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startSpeed = 0f;
            main.startSize = 0.03f;
            main.startColor = new Color(0.75f, 0.8f, 0.85f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = particles.emission;
            emission.rateOverTime = _maxRainPerSecond;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1f;
            renderer.sharedMaterial = DefaultMaterial();
            _builtRain = particles;
            return rain;
        }

        private void ShapeDefaultRain(ParticleSystem particles, WeatherSpec spec)
        {
            // 降り始めから地面を少し過ぎるまで粒を残すのは、高さちょうどで消すと地面の手前で雨が途切れて見えるため。
            var lifetime = spec.RainHeight / spec.RainFallSpeed * 1.2f;
            var main = particles.main;
            main.startLifetime = lifetime;
            main.maxParticles = Mathf.CeilToInt(_maxRainPerSecond * lifetime) + 1;

            var shape = particles.shape;
            shape.position = new Vector3(0f, spec.RainHeight, 0f);
            shape.scale = new Vector3(spec.RainAreaSize, 0.1f, spec.RainAreaSize);

            var velocity = particles.velocityOverLifetime;
            velocity.y = new ParticleSystem.MinMaxCurve(-spec.RainFallSpeed);
        }

        private static Color ToColor(PaletteColor color)
        {
            return new Color(color.R, color.G, color.B);
        }

        // プリミティブを作るのは、その描画パイプラインの既定の材質を得るため
        private static Material DefaultMaterial()
        {
            var probe = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var material = probe.GetComponent<Renderer>().sharedMaterial;
            DestroyImmediate(probe);
            return material;
        }

        private struct SceneLook
        {
            private Light _sun;
            private AmbientMode _ambientMode;
            private Color _ambientLight;
            private bool _fog;
            private FogMode _fogMode;
            private float _fogDensity;
            private Color _fogColor;
            private Light _light;
            private Quaternion _lightRotation;
            private Color _lightColor;
            private float _lightIntensity;

            // 作った光は自分の子で一緒に消えるので、戻すのはシーンにあった光だけでよい。
            public static SceneLook Capture(Light changed)
            {
                var sun = changed;
                return new SceneLook
                {
                    _sun = RenderSettings.sun,
                    _ambientMode = RenderSettings.ambientMode,
                    _ambientLight = RenderSettings.ambientLight,
                    _fog = RenderSettings.fog,
                    _fogMode = RenderSettings.fogMode,
                    _fogDensity = RenderSettings.fogDensity,
                    _fogColor = RenderSettings.fogColor,
                    _light = sun,
                    _lightRotation = sun != null ? sun.transform.rotation : Quaternion.identity,
                    _lightColor = sun != null ? sun.color : Color.white,
                    _lightIntensity = sun != null ? sun.intensity : 1f,
                };
            }

            public void Restore()
            {
                RenderSettings.sun = _sun;
                RenderSettings.ambientMode = _ambientMode;
                RenderSettings.ambientLight = _ambientLight;
                RenderSettings.fog = _fog;
                RenderSettings.fogMode = _fogMode;
                RenderSettings.fogDensity = _fogDensity;
                RenderSettings.fogColor = _fogColor;
                if (_light != null)
                {
                    _light.transform.rotation = _lightRotation;
                    _light.color = _lightColor;
                    _light.intensity = _lightIntensity;
                }
            }
        }
    }
}
