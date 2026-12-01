using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothPreviewSession : IDisposable
    {
        // エディターが止まった後の 1 フレームで布が飛ばないよう、1 回に進める時間をここで切る。
        public const float DefaultMaxStep = 1f / 20f;

        private readonly ClothDeformer _deformer;
        private readonly bool _createdDeformer;
        private readonly ClothSetting _previousSetting;
        private readonly ClothSolverKind _previousSolverKind;
        private readonly GameObject _animationRoot;
        private readonly AnimationClip _clip;
        private readonly float _maxStep;
        private AnimationModeDriver _driver;
        private double _lastTick;
        private float _time;
        private bool _disposed;

        private ClothPreviewSession(
            ClothDeformer deformer,
            bool createdDeformer,
            ClothSetting previousSetting,
            ClothSolverKind previousSolverKind,
            GameObject animationRoot,
            AnimationClip clip,
            float maxStep,
            double now)
        {
            _deformer = deformer;
            _createdDeformer = createdDeformer;
            _previousSetting = previousSetting;
            _previousSolverKind = previousSolverKind;
            _animationRoot = animationRoot;
            _clip = clip;
            _maxStep = maxStep;
            _lastTick = now;
        }

        public ClothDeformer Deformer => _deformer;

        public float Time => _time;

        public bool IsRunning => !_disposed && _deformer != null && _deformer.IsSimulating;

        // 焼いた結果が古いと揺れが合わないので、始める前に焼き直す。
        public static ClothPreviewSession Start(
            ClothSetting setting,
            SkinnedMeshRenderer renderer,
            GameObject animationRoot,
            AnimationClip clip,
            double now,
            float maxStep = DefaultMaxStep)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            if (!(maxStep > 0f) || float.IsInfinity(maxStep))
            {
                throw new ArgumentOutOfRangeException(nameof(maxStep), maxStep, "must be finite and positive");
            }

            if (Application.isPlaying)
            {
                throw new InvalidOperationException("the cloth preview runs only outside Play Mode; in Play Mode the ClothDeformer moves the cloth itself");
            }

            if (renderer.sharedMesh != setting.Mesh)
            {
                throw new ArgumentException(
                    $"'{renderer.name}' draws '{(renderer.sharedMesh != null ? renderer.sharedMesh.name : "no mesh")}', not the mesh of cloth setting '{setting.name}'",
                    nameof(renderer));
            }

            ClothCookMenu.Cook(setting);

            var deformer = renderer.GetComponent<ClothDeformer>();
            var created = deformer == null;
            if (created)
            {
                deformer = renderer.gameObject.AddComponent<ClothDeformer>();
                // プレビューのためだけに足したので、シーンに保存されず、Inspector にも出ないようにする。
                deformer.hideFlags = HideFlags.HideAndDontSave;
            }

            var session = new ClothPreviewSession(
                deformer, created, deformer.Setting, deformer.SolverKind, animationRoot, clip, maxStep, now);
            try
            {
                deformer.SolverKind = ClothSolverKind.Cpu;
                deformer.Setting = setting;
                if (!deformer.Activate())
                {
                    throw new InvalidOperationException($"the cloth on '{renderer.name}' did not start; the Console says why");
                }

                if (clip != null && animationRoot != null)
                {
                    session._driver = ScriptableObject.CreateInstance<AnimationModeDriver>();
                    session._driver.hideFlags = HideFlags.HideAndDontSave;
                    AnimationMode.StartAnimationMode(session._driver);
                }

                session.Sample();
                return session;
            }
            catch
            {
                session.Dispose();
                throw;
            }
        }

        public bool Tick(double now)
        {
            if (!IsRunning)
            {
                return false;
            }

            var step = Mathf.Clamp((float)(now - _lastTick), 0f, _maxStep);
            _lastTick = now;
            _time += step;
            Sample();
            _deformer.Advance(step);
            return _deformer.IsSimulating;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_driver != null)
            {
                if (AnimationMode.InAnimationMode(_driver))
                {
                    AnimationMode.StopAnimationMode(_driver);
                }

                Object.DestroyImmediate(_driver);
                _driver = null;
            }

            if (_deformer == null)
            {
                return;
            }

            _deformer.Deactivate();
            if (_createdDeformer)
            {
                Object.DestroyImmediate(_deformer);
                return;
            }

            // 元からあった ClothDeformer はシーンの値なので、プレビューで差し替えた分を戻す。
            _deformer.Setting = _previousSetting;
            _deformer.SolverKind = _previousSolverKind;
        }

        private void Sample()
        {
            if (_driver == null || _clip == null || _animationRoot == null)
            {
                return;
            }

            var length = _clip.length;
            var time = length > 0f ? Mathf.Repeat(_time, length) : 0f;
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(_animationRoot, _clip, time);
            AnimationMode.EndSampling();
        }
    }
}
