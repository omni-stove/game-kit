using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class WeatherControllerTests
    {
        private const float _angleTolerance = 0.01f;

        private const float _intensityTolerance = 1e-4f;

        private readonly List<Object> _objects = new List<Object>();
        private WeatherController _controller;
        private Light _sun;
        private bool _fog;
        private float _fogDensity;
        private FogMode _fogMode;
        private Color _fogColor;
        private AmbientMode _ambientMode;
        private Color _ambientLight;
        private Light _renderSun;
        private Func<WeatherSpec> _tuningSource;
        private Func<TimeOfDaySpec> _timeOfDaySource;

        [SetUp]
        public void SetUp()
        {
            _tuningSource = WeatherController.TuningSource;
            _timeOfDaySource = TimeOfDayController.TuningSource;
            TimeOfDayController.TuningSource = () => TimeOfDaySpec.Default;
            _fog = RenderSettings.fog;
            _fogDensity = RenderSettings.fogDensity;
            _fogMode = RenderSettings.fogMode;
            _fogColor = RenderSettings.fogColor;
            _ambientMode = RenderSettings.ambientMode;
            _ambientLight = RenderSettings.ambientLight;
            _renderSun = RenderSettings.sun;

            var sun = Track(new GameObject("WeatherControllerTests.Sun"));
            _sun = sun.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.intensity = 0.7f;
            _sun.color = Color.red;

            var go = Track(new GameObject("WeatherControllerTests.Weather"));
            _controller = go.AddComponent<WeatherController>();
            _controller.Sun = _sun;
            _controller.ApplySpec(WeatherSpec.Default);
        }

        [TearDown]
        public void TearDown()
        {
            if (_controller != null)
            {
                _controller.RestoreScene();
            }

            foreach (var o in _objects)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }

            _objects.Clear();
            RenderSettings.fog = _fog;
            RenderSettings.fogDensity = _fogDensity;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientLight = _ambientLight;
            RenderSettings.sun = _renderSun;
            WeatherController.TuningSource = _tuningSource;
            WeatherController.ReloadTuning();
            TimeOfDayController.TuningSource = _timeOfDaySource;
        }

        [Test]
        public void OfflineTheRulesRainyNightIsShown()
        {
            _controller.Rules = Rules(WeatherSpec.StormNightId, WeatherSpec.StormNightId);

            var choice = _controller.SelectFromRules();

            Assert.That(choice.Weather.Id, Is.EqualTo(WeatherSpec.StormNightId));
            Assert.That(choice.TimeOfDay.Id, Is.EqualTo(WeatherSpec.StormNightId));
            Assert.That(_controller.Current, Is.EqualTo(choice));
            Assert.That(Quaternion.Angle(_sun.transform.rotation, Quaternion.Euler(50f, 164f, 0f)), Is.LessThan(_angleTolerance),
                "23:00 is 4/5 of the way from the 19:00 keyframe (10, 100) to the 0:00 one (60, 180)");
            Assert.That(_sun.intensity, Is.EqualTo(0.065f).Within(_intensityTolerance), "4/5 of the way from the 19:00 keyframe (0.05) to the 0:00 one (0.15), halved by full rain");
            Assert.That(_sun.color, Is.EqualTo(Expected(TimeOfDaySpec.Default.LightAt(23f).Color)));
            Assert.That(RenderSettings.sun, Is.SameAs(_sun));
            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(RenderSettings.fogDensity, Is.EqualTo(0.05f));
            Assert.That(RenderSettings.fogColor, Is.EqualTo(new Color(0.12f, 0.11f, 0.13f)));
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Flat));
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(new Color(0.09f, 0.09f, 0.13f)));
            Assert.That(_controller.RainObject, Is.Not.Null);
            Assert.That(_controller.RainObject.activeSelf, Is.True);
            Assert.That(_controller.RainObject.name, Is.EqualTo(WeatherController.RainName));
            var rain = _controller.RainObject.GetComponent<ParticleSystem>();
            Assert.That(rain, Is.Not.Null, "with no prefab wired a rain is built");
            Assert.That(rain.emission.rateOverTimeMultiplier, Is.EqualTo(WeatherController.DefaultMaxRainPerSecond));
            Assert.That(
                Quaternion.Angle(_controller.RainObject.transform.rotation, Quaternion.Euler(0f, WeatherController.DefaultWindYawDegrees, WeatherController.DefaultMaxWindTiltDegrees)),
                Is.LessThan(_angleTolerance),
                "full wind tilts the rain fully");
        }

        [Test]
        public void WithoutRulesTheSpecDefaultClearNoonIsShown()
        {
            var choice = _controller.SelectFromRules();

            Assert.That(choice.Weather.Id, Is.EqualTo(WeatherSpec.ClearNoonId));
            Assert.That(Quaternion.Angle(_sun.transform.rotation, Quaternion.Euler(70f, 180f, 0f)), Is.LessThan(_angleTolerance), "the 12:00 keyframe's direction");
            Assert.That(_sun.intensity, Is.EqualTo(1.1f).Within(_intensityTolerance), "the 12:00 keyframe of the time of day");
            Assert.That(_sun.color, Is.EqualTo(new Color(1f, 0.97f, 0.9f)));
            Assert.That(RenderSettings.fog, Is.False);
            Assert.That(_controller.RainObject, Is.Null, "no rain is built for a dry sky");
        }

        [Test]
        public void EmptyRuleIdsUseTheMapDefaults()
        {
            _controller.Rules = Rules(string.Empty, string.Empty);
            _controller.MapWeatherId = WeatherSpec.OvercastDuskId;
            _controller.MapTimeOfDayId = WeatherSpec.StormNightId;

            var choice = _controller.SelectFromRules();

            Assert.That(choice.Weather.Id, Is.EqualTo(WeatherSpec.OvercastDuskId));
            Assert.That(choice.TimeOfDay.Id, Is.EqualTo(WeatherSpec.StormNightId));
            Assert.That(RenderSettings.fogDensity, Is.EqualTo(0.02f));
            Assert.That(_sun.intensity, Is.EqualTo(0.13f).Within(_intensityTolerance));
            Assert.That(RenderSettings.fogColor, Is.EqualTo(new Color(0.12f, 0.11f, 0.13f)), "the fog colour follows the time of day");
        }

        [Test]
        public void TheLightIsReadFromTheWiredTimeOfDay()
        {
            var keyframes = new[] { new TimeOfDayKeyframe(0f, new PaletteColor(0.2f, 0.4f, 0.6f), 0.8f, 30f, 0f) };
            var timeOfDay = Track(new GameObject("WeatherControllerTests.TimeOfDay")).AddComponent<TimeOfDayController>();
            timeOfDay.ApplySpec(new TimeOfDaySpec(keyframes: keyframes));
            _controller.TimeOfDay = timeOfDay;

            _controller.Select(WeatherSpec.StormNightId, null);

            Assert.That(_controller.LightSpec, Is.SameAs(timeOfDay.Spec));
            Assert.That(_sun.color, Is.EqualTo(new Color(0.2f, 0.4f, 0.6f)));
            Assert.That(_sun.intensity, Is.EqualTo(0.4f).Within(_intensityTolerance), "full rain halves the light");
            Assert.That(Quaternion.Angle(_sun.transform.rotation, Quaternion.Euler(30f, 0f, 0f)), Is.LessThan(_angleTolerance));
        }

        [Test]
        public void AnEarlierDawnInTheDataLightsTheMorningFromTheEast()
        {
            var keyframes = new[]
            {
                new TimeOfDayKeyframe(0f, new PaletteColor(0.5f, 0.6f, 0.9f), 0.2f, 60f, 180f, night: true),
                new TimeOfDayKeyframe(4.5f, new PaletteColor(1f, 0.6f, 0.35f), 0.4f, 5f, 90f),
                new TimeOfDayKeyframe(12f, new PaletteColor(1f, 1f, 1f), 1f, 70f, 180f),
                new TimeOfDayKeyframe(19f, new PaletteColor(0.4f, 0.45f, 0.7f), 0.05f, 10f, 100f, night: true),
            };
            TimeOfDayController.TuningSource = () => new TimeOfDaySpec(keyframes: keyframes);
            var fiveAm = new WeatherPreset("five-am", null, 5f, 0f, 0f, 0f, new PaletteColor(0.3f, 0.3f, 0.3f), new PaletteColor(0.5f, 0.5f, 0.5f));
            _controller.ApplySpec(new WeatherSpec(new[] { fiveAm }, "five-am"));

            var choice = _controller.Select("five-am", null);

            var light = choice.LightIn(_controller.LightSpec);
            Assert.That(choice.IsNightIn(_controller.LightSpec), Is.False, "the day starts at the 4:30 keyframe");
            Assert.That(light.YawDegrees, Is.EqualTo(90f + (90f * 0.5f / 7.5f)).Within(1e-3f), "half an hour into the 4:30 to 12:00 turn from east to south");
            Assert.That(Quaternion.Angle(_sun.transform.rotation, Quaternion.Euler(light.PitchDegrees, light.YawDegrees, 0f)), Is.LessThan(_angleTolerance));
            Assert.That(_sun.color, Is.EqualTo(Expected(light.Color)), "the colour and the direction come from the same keyframes");
        }

        [Test]
        public void SwitchingTheWeatherKeepsTheTimeOfDayLightAndDimsItForTheRain()
        {
            _controller.RainLightScale = 0.25f;
            _controller.Select(WeatherSpec.ClearNoonId, WeatherSpec.ClearNoonId);
            var color = _sun.color;
            var intensity = _sun.intensity;
            var rotation = _sun.transform.rotation;

            _controller.Select(WeatherSpec.StormNightId, WeatherSpec.ClearNoonId);

            Assert.That(_sun.color, Is.EqualTo(color), "the rain does not change the colour of the same hour");
            Assert.That(Quaternion.Angle(_sun.transform.rotation, rotation), Is.LessThan(_angleTolerance));
            Assert.That(_sun.intensity, Is.EqualTo(intensity * 0.25f).Within(_intensityTolerance));
            Assert.That(RenderSettings.fogColor, Is.EqualTo(new Color(0.7f, 0.72f, 0.75f)));
        }

        [Test]
        public void ALightSharedWithTheTimeOfDayFollowsTheHourAndIsDimmedByTheRain()
        {
            var timeOfDay = SharedTimeOfDay();

            _controller.Select(WeatherSpec.StormNightId, null);

            AssertSun(new Color(0.2f, 0.4f, 0.6f), 0.4f, 30f, 10f, "the time of day's hour is shown, not the weather's 23:00");
            Assert.That(timeOfDay.LightIntensityScale, Is.EqualTo(0.5f));

            timeOfDay.Advance(60f);

            AssertSun(new Color(0.4f, 0.4f, 0.4f), 0.5f, 45f, 55f, "the rain stays on the light as the hour moves");

            _controller.Select(WeatherSpec.ClearNoonId, null);
            timeOfDay.Advance(0f);

            AssertSun(new Color(0.4f, 0.4f, 0.4f), 1f, 45f, 55f, "a dry sky leaves the hour's light as it is");
            Assert.That(RenderSettings.sun, Is.SameAs(_sun));
        }

        [Test]
        public void ALightSharedWithTheTimeOfDayIsPutBackInEitherOrder()
        {
            var timeOfDay = SharedTimeOfDay();
            _controller.Select(WeatherSpec.StormNightId, null);
            timeOfDay.Advance(60f);

            _controller.RestoreScene();
            timeOfDay.RestoreLight();

            AssertSunIsTheScenes();
            Assert.That(timeOfDay.LightIntensityScale, Is.EqualTo(1f), "restoring the weather takes its rain off the time of day");

            timeOfDay.SetHours(0f);
            _controller.Select(WeatherSpec.StormNightId, null);
            timeOfDay.Advance(30f);

            timeOfDay.RestoreLight();
            _controller.RestoreScene();

            AssertSunIsTheScenes();
        }

        [Test]
        public void TheBuiltRainUsesTheSpecsHeightSpeedAndArea()
        {
            _controller.ApplySpec(new WeatherSpec(rainHeight: 30f, rainFallSpeed: 10f, rainAreaSize: 60f));

            _controller.Select(WeatherSpec.StormNightId, null);

            var rain = _controller.RainObject.GetComponent<ParticleSystem>();
            Assert.That(rain.shape.position, Is.EqualTo(new Vector3(0f, 30f, 0f)));
            Assert.That(rain.shape.scale, Is.EqualTo(new Vector3(60f, 0.1f, 60f)));
            Assert.That(rain.velocityOverLifetime.y.constant, Is.EqualTo(-10f));
            Assert.That(rain.main.startLifetime.constant, Is.EqualTo(3.6f).Within(_intensityTolerance));

            _controller.ApplySpec(new WeatherSpec(rainHeight: 5f));

            Assert.That(rain.shape.position, Is.EqualTo(new Vector3(0f, 5f, 0f)), "a new spec reshapes the rain that is falling");
            Assert.That(rain.shape.scale, Is.EqualTo(new Vector3(WeatherSpec.DefaultRainAreaSize, 0.1f, WeatherSpec.DefaultRainAreaSize)));
        }

        [Test]
        public void TheRainFollowsTheWiredCamera()
        {
            var camera = Track(new GameObject("WeatherControllerTests.Camera")).AddComponent<Camera>();
            camera.transform.position = new Vector3(3f, 4f, 5f);
            _controller.RainCamera = camera;

            Assert.That(_controller.RainCameraToUse, Is.SameAs(camera));
            _controller.RainCamera = null;
            Assert.That(_controller.RainCameraToUse, Is.SameAs(Camera.main), "an empty slot falls back to Camera.main");
        }

        [Test]
        public void AChoiceFromTheServerIsKeptOverTheOfflineRules()
        {
            _controller.Rules = Rules(WeatherSpec.ClearNoonId, WeatherSpec.ClearNoonId);
            _controller.Select(WeatherSpec.StormNightId, null);

            var choice = _controller.SelectFromRules();

            Assert.That(choice.Weather.Id, Is.EqualTo(WeatherSpec.StormNightId));
            Assert.That(_controller.RainObject.activeSelf, Is.True);
        }

        [Test]
        public void ClearingTheRainHidesIt()
        {
            _controller.Select(WeatherSpec.StormNightId, null);
            _controller.Select(WeatherSpec.ClearNoonId, null);

            Assert.That(_controller.RainObject.activeSelf, Is.False);
            Assert.That(RenderSettings.fog, Is.False);
        }

        [Test]
        public void ARainPrefabIsUsedAndScaledByTheIntensity()
        {
            var prefab = Track(new GameObject("WeatherControllerTests.RainPrefab"));
            var particles = prefab.AddComponent<ParticleSystem>();
            var emission = particles.emission;
            emission.rateOverTime = 200f;
            _controller.RainPrefab = prefab;
            var rain = Drizzle();
            _controller.ApplySpec(new WeatherSpec(new[] { rain }));

            _controller.Select("drizzle", null);

            var instance = _controller.RainObject;
            Assert.That(instance, Is.Not.SameAs(prefab));
            Assert.That(instance.transform.parent, Is.SameAs(_controller.transform));
            Assert.That(instance.GetComponent<ParticleSystem>().emission.rateOverTimeMultiplier, Is.EqualTo(50f));
        }

        [Test]
        public void TheRainLoopPlaysAtTheIntensityVolume()
        {
            var clip = AudioClip.Create("WeatherControllerTests.Rain", 441, 1, 44100, false);
            _objects.Add(clip);
            _controller.RainLoop = clip;

            _controller.Select(WeatherSpec.StormNightId, null);

            Assert.That(_controller.RainSound, Is.Not.Null);
            Assert.That(_controller.RainSound.clip, Is.SameAs(clip));
            Assert.That(_controller.RainSound.loop, Is.True);
            Assert.That(_controller.RainSound.volume, Is.EqualTo(WeatherController.DefaultRainVolume));
        }

        [Test]
        public void WithoutAWiredLightOneIsBuilt()
        {
            _controller.Sun = null;
            RenderSettings.sun = null;
            // RenderSettings.sun falls back to the brightest active directional light, so the open scene's lights are turned off here.
            var sceneLights = new List<GameObject>();
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type == LightType.Directional)
                {
                    sceneLights.Add(light.gameObject);
                    light.gameObject.SetActive(false);
                }
            }

            try
            {
                _controller.Select(WeatherSpec.OvercastDuskId, null);
            }
            finally
            {
                foreach (var sceneLight in sceneLights)
                {
                    sceneLight.SetActive(true);
                }
            }

            var built = _controller.AppliedLight;
            Assert.That(built, Is.Not.Null);
            Assert.That(built.name, Is.EqualTo(WeatherController.SunName));
            Assert.That(built.type, Is.EqualTo(LightType.Directional));
            Assert.That(built.transform.parent, Is.SameAs(_controller.transform));
            Assert.That(built.intensity, Is.EqualTo(0.225f).Within(_intensityTolerance), "halfway from the 18:00 keyframe (0.4) to the 19:00 one (0.05)");
        }

        [Test]
        public void AnUnknownRuleIdWarnsAndFallsBack()
        {
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(WeatherLog.UnknownId(WeatherLog.WeatherIdItem, "sandstorm", WeatherSpec.ClearNoonId))));

            var choice = _controller.Select("sandstorm", null);

            Assert.That(choice.Weather.Id, Is.EqualTo(WeatherSpec.ClearNoonId));
        }

        [Test]
        public void SelectingTheSameSkyAgainKeepsTheRainThatIsFalling()
        {
            var first = _controller.Select(WeatherSpec.StormNightId, WeatherSpec.StormNightId);
            var rain = _controller.RainObject;

            var again = _controller.Select(WeatherSpec.StormNightId, WeatherSpec.StormNightId);

            Assert.That(again, Is.EqualTo(first));
            Assert.That(_controller.RainObject, Is.SameAs(rain));
            Assert.That(_controller.RainObject.activeSelf, Is.True);
        }

        [Test]
        public void RestoringPutsTheSceneLookBack()
        {
            RenderSettings.fog = false;
            _controller.Select(WeatherSpec.StormNightId, null);

            _controller.RestoreScene();

            Assert.That(RenderSettings.fog, Is.False);
            Assert.That(_sun.intensity, Is.EqualTo(0.7f));
            Assert.That(_sun.color, Is.EqualTo(Color.red));
            Assert.That(_controller.Current.HasValue, Is.False);
            Assert.That(_controller.RainObject.activeSelf, Is.False);
        }

        [Test]
        public void WithoutASpecTheGamesTuningSourceIsRead()
        {
            var drizzle = Drizzle();
            var fromGame = new WeatherSpec(new[] { drizzle });
            WeatherController.TuningSource = () => fromGame;

            var controller = Fresh("Source");

            Assert.That(WeatherController.Tuning, Is.SameAs(fromGame));
            Assert.That(controller.Spec, Is.SameAs(fromGame));
            Assert.That(controller.Select(null, null).Weather, Is.SameAs(drizzle));
        }

        [Test]
        public void ASourceThatGivesNothingFallsBackToResources()
        {
            WeatherController.TuningSource = () => null;
            WeatherController.ReloadTuning();

            var bundled = Resources.Load<TextAsset>(WeatherJson.ResourcePath);
            var expected = bundled != null ? WeatherJson.Parse(bundled.text, WeatherJson.ResourcePath) : WeatherSpec.Default;

            var tuning = WeatherController.Tuning;

            Assert.That(tuning.Presets.Count, Is.EqualTo(expected.Presets.Count));
            Assert.That(tuning.DefaultPreset.Id, Is.EqualTo(expected.DefaultPreset.Id));
            Assert.That(WeatherController.Tuning, Is.SameAs(tuning), "Resources are read once until reloaded");
        }

        [Test]
        public void TheSceneTuningIsReadBeforeTheGamesSource()
        {
            WeatherController.TuningSource = () => WeatherSpec.Default;
            var asset = new TextAsset(
                "{\"presets\": [{\"id\": \"fog\", \"timeOfDayHours\": 6.5, \"fogDensity\": 0.08, \"rainIntensity\": 0, \"windStrength\": 0, "
                + "\"ambientColor\": [0.3, 0.3, 0.3], \"fogColor\": [0.6, 0.5, 0.4]}]}");
            asset.name = "weather-scene";
            _objects.Add(asset);
            var controller = Fresh("Scene");

            controller.WeatherTuning = asset;

            Assert.That(controller.Spec.Presets.Count, Is.EqualTo(1));
            Assert.That(controller.Spec.DefaultPreset.Id, Is.EqualTo("fog"));
        }

        [Test]
        public void ABadSceneTuningIsReportedAndTheGamesSourceIsUsed()
        {
            WeatherController.TuningSource = () => WeatherSpec.Default;
            var asset = new TextAsset("{\"presets\": []}");
            asset.name = "weather-bad";
            _objects.Add(asset);
            var controller = Fresh("Bad");
            controller.WeatherTuning = asset;
            LogAssert.Expect(LogType.Error, new Regex("(?s)^" + Regex.Escape(WeatherLog.LogTag) + ".*" + Regex.Escape("using the default values instead")));

            Assert.That(controller.Spec, Is.SameAs(WeatherSpec.Default));
        }

        [Test]
        public void TextOfNoTuningIsTheFallback()
        {
            Assert.That(WeatherController.Read(null, "none", WeatherSpec.Default), Is.SameAs(WeatherSpec.Default));
            Assert.Throws<ArgumentNullException>(() => WeatherController.Read("{}", "none", null));
        }

        [Test]
        public void RulesBuiltInCodeAreKeptForThisRunOnly()
        {
            var rules = Rules(WeatherSpec.OvercastDuskId, null);

            _controller.Rules = rules;

            Assert.That(_controller.Rules, Is.SameAs(rules));
            Assert.That(new SerializedObject(_controller).FindProperty("_rules").objectReferenceValue, Is.Null);
            Assert.That(_controller.SelectFromRules().Weather.Id, Is.EqualTo(WeatherSpec.OvercastDuskId));

            _controller.Rules = null;
            Assert.That(_controller.Rules, Is.Null);
        }

        [Test]
        public void AWiredAssetWithoutWeatherIdsWarnsOnceAndUsesTheMap()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "NotRules";
            _objects.Add(asset);
            var serialized = new SerializedObject(_controller);
            serialized.FindProperty("_rules").objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _controller.MapWeatherId = WeatherSpec.StormNightId;
            var warnings = new List<string>();
            void Collect(string line, string stack, LogType type)
            {
                if (type == LogType.Warning)
                {
                    warnings.Add(line);
                }
            }

            WeatherChoice choice;
            Application.logMessageReceived += Collect;
            try
            {
                choice = _controller.SelectFromRules();
                _controller.RestoreScene();
                _controller.SelectFromRules();
            }
            finally
            {
                Application.logMessageReceived -= Collect;
            }

            Assert.That(_controller.Rules, Is.Null);
            Assert.That(choice.Weather.Id, Is.EqualTo(WeatherSpec.StormNightId));
            Assert.That(warnings, Is.EqualTo(new[] { WeatherLog.NotWeatherRules("NotRules", nameof(InputActionAsset)) }));
        }

        private WeatherController Fresh(string name)
        {
            var go = Track(new GameObject("WeatherControllerTests." + name));
            var controller = go.AddComponent<WeatherController>();
            controller.Sun = _sun;
            return controller;
        }

        // 0 時と 12 時のキーフレームの間を 1 日 240 秒で進むので、60 秒で 6 時のちょうど中間になる。
        private TimeOfDayController SharedTimeOfDay()
        {
            var keyframes = new[]
            {
                new TimeOfDayKeyframe(0f, new PaletteColor(0.2f, 0.4f, 0.6f), 0.8f, 30f, 10f),
                new TimeOfDayKeyframe(12f, new PaletteColor(0.6f, 0.4f, 0.2f), 1.2f, 60f, 100f),
            };
            var timeOfDay = Track(new GameObject("WeatherControllerTests.SharedTimeOfDay")).AddComponent<TimeOfDayController>();
            timeOfDay.ApplySpec(new TimeOfDaySpec(dayLengthSeconds: 240f, startHours: 0f, keyframes: keyframes));
            timeOfDay.TargetLight = _sun;
            _controller.TimeOfDay = timeOfDay;
            return timeOfDay;
        }

        private void AssertSun(Color color, float intensity, float pitch, float yaw, string message)
        {
            Assert.That(_sun.color.r, Is.EqualTo(color.r).Within(_intensityTolerance), message);
            Assert.That(_sun.color.g, Is.EqualTo(color.g).Within(_intensityTolerance), message);
            Assert.That(_sun.color.b, Is.EqualTo(color.b).Within(_intensityTolerance), message);
            Assert.That(_sun.intensity, Is.EqualTo(intensity).Within(_intensityTolerance), message);
            Assert.That(Quaternion.Angle(_sun.transform.rotation, Quaternion.Euler(pitch, yaw, 0f)), Is.LessThan(_angleTolerance), message);
        }

        private void AssertSunIsTheScenes()
        {
            Assert.That(_sun.color, Is.EqualTo(Color.red));
            Assert.That(_sun.intensity, Is.EqualTo(0.7f));
            Assert.That(Quaternion.Angle(_sun.transform.rotation, Quaternion.identity), Is.LessThan(_angleTolerance));
        }

        private static WeatherPreset Drizzle()
        {
            return new WeatherPreset("drizzle", null, 15f, 0f, 0.25f, 0f, new PaletteColor(0.4f, 0.4f, 0.45f), new PaletteColor(0.6f, 0.6f, 0.65f));
        }

        private static Color Expected(PaletteColor color)
        {
            return new Color(color.R, color.G, color.B);
        }

        private static IWeatherRules Rules(string weatherId, string timeOfDayId)
        {
            return new FixedRules(weatherId, timeOfDayId);
        }

        private GameObject Track(GameObject go)
        {
            _objects.Add(go);
            return go;
        }

        private sealed class FixedRules : IWeatherRules
        {
            public FixedRules(string weatherId, string timeOfDayId)
            {
                WeatherId = weatherId;
                TimeOfDayId = timeOfDayId;
            }

            public string WeatherId { get; }

            public string TimeOfDayId { get; }
        }
    }
}
