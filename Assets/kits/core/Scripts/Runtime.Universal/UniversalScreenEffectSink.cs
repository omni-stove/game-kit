using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Universal
{
    public sealed class UniversalScreenEffectSink : IScreenEffectSink, IDisposable
    {
        public const string ProfileResourcePath = "GameKit/ScreenEffects";
        public const string VolumeObjectName = "GameKit ScreenEffects";

        // ゲームの Volume より後に混ぜて、効果をその上に重ねる。
        public const float VolumePriority = 1000f;

        // profile が効果を持たないか、その値を上書きにしていないときの、強さ 1 での値。
        public const float DefaultMotionBlurMax = 0.5f;
        public const float DefaultRadialBlurMax = 1f;
        public const float DefaultChromaticAberrationMax = 1f;
        public const float DefaultVignetteMax = 0.45f;
        public const float DefaultLensDistortionMax = -0.4f;
        public const float DefaultFlashExposureMax = 1.5f;
        public const float DefaultFocusStart = 1f;
        public const float DefaultFocusEnd = 20f;

        public static readonly Color DefaultFlashColor = Color.white;

        private readonly Func<VolumeProfile> _template;

        private GameObject _host;
        private Volume _volume;
        private VolumeProfile _profile;

        private MotionBlur _motionBlur;
        private RadialBlurVolume _radialBlur;
        private ChromaticAberration _chromaticAberration;
        private Vignette _vignette;
        private LensDistortion _lensDistortion;
        private ColorAdjustments _flash;
        private DepthOfField _depthOfField;

        private float _motionBlurMax;
        private float _radialBlurMax;
        private float _chromaticAberrationMax;
        private float _vignetteMax;
        private float _lensDistortionMax;
        private float _flashExposureMax;
        private Color _flashColor;
        private float _focusStart;
        private float _focusEnd;

        // template はテストが profile を渡すため。渡さなければ Resources/GameKit/ScreenEffects の VolumeProfile。
        public UniversalScreenEffectSink(Func<VolumeProfile> template = null)
        {
            _template = template ?? (() => Resources.Load<VolumeProfile>(ProfileResourcePath));
        }

        public Volume Volume => _volume;

        public VolumeProfile Profile => _profile;

        public void Apply(ScreenEffectWeights weights)
        {
            if (_volume == null)
            {
                // 効果を一度も出さないゲームには Volume を作らない。
                if (weights.IsZero)
                {
                    return;
                }

                Create();
            }

            if (weights.IsZero)
            {
                _volume.weight = 0f;
                return;
            }

            _volume.weight = 1f;

            Scale(_motionBlur, _motionBlur.intensity, _motionBlurMax, weights.MotionBlur);
            Scale(_radialBlur, _radialBlur.intensity, _radialBlurMax, weights.RadialBlur);
            Scale(_chromaticAberration, _chromaticAberration.intensity, _chromaticAberrationMax, weights.ChromaticAberration);
            Scale(_vignette, _vignette.intensity, _vignetteMax, weights.Vignette);
            Scale(_lensDistortion, _lensDistortion.intensity, _lensDistortionMax, weights.LensDistortion);
            Scale(_flash, _flash.postExposure, _flashExposureMax, weights.Flash);
            _flash.colorFilter.value = Color.Lerp(Color.white, _flashColor, weights.Flash);

            _depthOfField.active = weights.DepthOfField > 0f;
            _depthOfField.gaussianStart.value = Mathf.Lerp(_focusEnd, _focusStart, weights.DepthOfField);
        }

        public void Dispose()
        {
            if (_profile != null)
            {
                foreach (var component in _profile.components)
                {
                    CoreUtils.Destroy(component);
                }

                CoreUtils.Destroy(_profile);
            }

            CoreUtils.Destroy(_host);

            _host = null;
            _volume = null;
            _profile = null;
            _motionBlur = null;
            _radialBlur = null;
            _chromaticAberration = null;
            _vignette = null;
            _lensDistortion = null;
            _flash = null;
            _depthOfField = null;
        }

        // 強さが 0 の効果を無効にしておかないと、上書きにした値 (0 など) がゲームの Volume の同じ効果を消してしまう。
        private static void Scale(VolumeComponent component, FloatParameter parameter, float max, float weight)
        {
            component.active = weight > 0f;
            parameter.value = max * weight;
        }

        private static float MaxOf(FloatParameter parameter, float fallback)
        {
            return parameter.overrideState ? parameter.value : fallback;
        }

        // 写しを作るのは、読み込んだアセットの値を書き換えると、エディターではそのまま保存されてしまうから。
        // VolumeProfile を Instantiate しても中の効果は元のアセットを指したままなので、効果ごとに写す。
        private static VolumeProfile CopyOf(VolumeProfile template)
        {
            var copy = ScriptableObject.CreateInstance<VolumeProfile>();
            copy.name = template.name;
            copy.hideFlags = HideFlags.DontSave;
            foreach (var component in template.components)
            {
                if (component == null)
                {
                    continue;
                }

                var clone = Object.Instantiate(component);
                clone.name = component.name;
                clone.hideFlags = HideFlags.DontSave;
                copy.components.Add(clone);
            }

            copy.isDirty = true;
            return copy;
        }

        private void Create()
        {
            // Volume だけが壊されたとき (シーンの外から消されたなど) に、前の profile を残さない。
            Dispose();

            var template = _template();
            if (template != null)
            {
                _profile = CopyOf(template);
            }
            else
            {
                _profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _profile.name = VolumeObjectName;
                _profile.hideFlags = HideFlags.DontSave;
            }

            _motionBlur = Ensure<MotionBlur>();
            _motionBlurMax = MaxOf(_motionBlur.intensity, DefaultMotionBlurMax);
            _motionBlur.intensity.overrideState = true;

            _radialBlur = Ensure<RadialBlurVolume>();
            _radialBlurMax = MaxOf(_radialBlur.intensity, DefaultRadialBlurMax);
            _radialBlur.intensity.overrideState = true;

            _chromaticAberration = Ensure<ChromaticAberration>();
            _chromaticAberrationMax = MaxOf(_chromaticAberration.intensity, DefaultChromaticAberrationMax);
            _chromaticAberration.intensity.overrideState = true;

            _vignette = Ensure<Vignette>();
            _vignetteMax = MaxOf(_vignette.intensity, DefaultVignetteMax);
            _vignette.intensity.overrideState = true;

            _lensDistortion = Ensure<LensDistortion>();
            _lensDistortionMax = MaxOf(_lensDistortion.intensity, DefaultLensDistortionMax);
            _lensDistortion.intensity.overrideState = true;

            _flash = Ensure<ColorAdjustments>();
            _flashExposureMax = MaxOf(_flash.postExposure, DefaultFlashExposureMax);
            _flashColor = _flash.colorFilter.overrideState ? _flash.colorFilter.value : DefaultFlashColor;
            _flash.postExposure.overrideState = true;
            _flash.colorFilter.overrideState = true;

            _depthOfField = Ensure<DepthOfField>();
            _focusStart = MaxOf(_depthOfField.gaussianStart, DefaultFocusStart);
            _focusEnd = MaxOf(_depthOfField.gaussianEnd, DefaultFocusEnd);
            _depthOfField.mode.value = DepthOfFieldMode.Gaussian;
            _depthOfField.mode.overrideState = true;
            _depthOfField.gaussianStart.overrideState = true;
            _depthOfField.gaussianEnd.value = _focusEnd;
            _depthOfField.gaussianEnd.overrideState = true;

            _host = new GameObject(VolumeObjectName)
            {
                hideFlags = HideFlags.DontSave,
            };

            // DontDestroyOnLoad は Play の外では使えないので、Edit Mode では呼ばない。
            if (Application.isPlaying)
            {
                Object.DontDestroyOnLoad(_host);
            }

            _volume = _host.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = VolumePriority;
            _volume.weight = 0f;
            _volume.sharedProfile = _profile;
        }

        private T Ensure<T>()
            where T : VolumeComponent
        {
            if (_profile.TryGet(out T component))
            {
                return component;
            }

            component = _profile.Add<T>();
            component.hideFlags = HideFlags.DontSave;
            return component;
        }
    }
}
