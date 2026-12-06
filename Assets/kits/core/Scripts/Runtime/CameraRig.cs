using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using UnityEngine;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Runtime
{
    // 追従と手触りの計算は CameraFollowModel と CameraFeelModel が持ち、ここは目標を読んで Camera に書くことだけを受け持つ。
    [DisallowMultipleComponent]
    public sealed class CameraRig : MonoBehaviour
    {
        public const string LogTag = "[CameraRig]";

        public const string DefaultsSource = "built-in defaults";

        public static readonly Vector3 DefaultOffset = new Vector3(0f, 3f, -6f);

        [SerializeField, Tooltip("追従の半減時間・デッドゾーン・先読み・遅れの上限の JSON。空なら Resources/" + CameraFollowJson.ResourcePath + " から読み、それも無ければ既定の値で動かす")]
        private AssetOverride<TextAsset> _followTuning;

        [SerializeField, Tooltip("速さで変わる FOV・傾き・パンチ・歩きの揺れの JSON。空なら Resources/" + CameraFeelJson.ResourcePath + " から読み、それも無ければ既定の値で動かす")]
        private AssetOverride<TextAsset> _feelTuning;

        [SerializeField, Tooltip("追従の焦点からカメラを置く位置までのずれ (ワールドの向き)")]
        private Vector3 _offset = DefaultOffset;

        [SerializeField, Tooltip("動かすカメラ。空ならこの GameObject の Camera")]
        private Camera _camera;

        private AccessibilitySettings _accessibility = AccessibilitySettings.Default;
        private CameraFollowModel _follow;
        private CameraFeelModel _feel;
        private string _followSource;
        private string _feelSource;
        private bool _warnedMissingTuning;

        private Func<NumericsVector3> _target;
        private Func<CameraFeelInput> _feelInput;
        private Transform _followedTransform;
        private bool _followsTransform;
        private NumericsVector3 _lastTarget;
        private bool _hasLastTarget;
        private NumericsVector3 _targetVelocity;

        private Camera _boundCamera;
        private float _baseFov;
        private bool _baseFovExplicit;
        private Quaternion _lookRotation = Quaternion.identity;
        private bool _suspended;
        private bool _warnedNoCamera;
        private CameraFeelSample _lastFeel;

        public CameraFollowSpec FollowSpec => Follower.Spec;

        public CameraFeelSpec FeelSpec => Feeler.Spec;

        // 読んだ data の出どころ。欄のアセットなら名前を引用符で、Resources ならそのパス、どちらも無いか読めなければ DefaultsSource。
        public string FollowSource
        {
            get
            {
                LoadModels();
                return _followSource;
            }
        }

        public string FeelSource
        {
            get
            {
                LoadModels();
                return _feelSource;
            }
        }

        public bool HasTarget => _target != null;

        public bool IsSuspended => _suspended;

        public Vector3 Focus => ToUnity(Follower.Focus);

        public CameraFeelSample Feel => _lastFeel;

        public TextAsset FollowTuning
        {
            get => _followTuning.Asset;
            set
            {
                _followTuning = value;
                _follow = null;
                _followSource = null;
            }
        }

        public TextAsset FeelTuning
        {
            get => _feelTuning.Asset;
            set
            {
                _feelTuning = value;
                _feel = null;
                _feelSource = null;
            }
        }

        public Vector3 Offset
        {
            get => _offset;
            set
            {
                if (!IsFinite(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "offset must have finite components");
                }

                _offset = value;
            }
        }

        // 替えると、次の Tick で新しいカメラの今の FOV を基準として読み直す。
        public Camera TargetCamera
        {
            get => _camera;
            set => _camera = value;
        }

        // FOV の足し分はこの基準に足す。カメラを初めて動かすときに、そのカメラの FOV から読む。
        public float BaseFov
        {
            get => _baseFov;
            set
            {
                if (!(value > 0f && value < 180f))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "base FOV must be between 0 and 180 degrees");
                }

                _baseFov = value;
                _baseFovExplicit = true;
            }
        }

        // 設定の保存はゲームが持つので、今の設定はゲームが渡す。次の Tick から効く。
        public AccessibilitySettings Accessibility
        {
            get => _accessibility;
            set => _accessibility = value ?? throw new ArgumentNullException(nameof(value));
        }

        private CameraFollowModel Follower
        {
            get
            {
                LoadModels();
                return _follow;
            }
        }

        private CameraFeelModel Feeler
        {
            get
            {
                LoadModels();
                return _feel;
            }
        }

        // feelInput が null なら、目標の動きから速さと横の速さだけを求める。歩きの位相が分からないので、接地していないものとして揺らさない。
        public void Follow(Func<NumericsVector3> target, Func<CameraFeelInput> feelInput = null)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _feelInput = feelInput;
            _followedTransform = null;
            _followsTransform = false;
            Restart();
        }

        public void Follow(Transform target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            Follow(() => ToNumerics(target.position));
            _followedTransform = target;
            _followsTransform = true;
        }

        public void Unfollow()
        {
            _target = null;
            _feelInput = null;
            _followedTransform = null;
            _followsTransform = false;
            Restart();
        }

        public void Punch(Vector3 direction, float strength)
        {
            Feeler.Punch(ToNumerics(direction), strength);
            Debug.Log(CameraRigLog.Punched(direction, strength), this);
        }

        // 遅れも先読みも捨てて、焦点を今の目標の位置に置き直す。目標が無ければ何もせず false を返す。
        public bool Snap()
        {
            if (_target == null || TargetLost())
            {
                return false;
            }

            var target = _target();
            if (!IsFinite(target))
            {
                return false;
            }

            Follower.Snap(target);
            Feeler.Reset();
            _lastFeel = CameraFeelSample.Zero;
            _lastTarget = target;
            _hasLastTarget = true;
            _targetVelocity = NumericsVector3.Zero;
            Debug.Log(CameraRigLog.Snapped(ToUnity(target)), this);

            if (!_suspended)
            {
                Apply(Follower.Focus, _lastFeel);
            }

            return true;
        }

        // カットなどほかの者がカメラを動かす間は true にして、Camera に書かないようにする。
        public void Suspend(bool suspended)
        {
            if (_suspended == suspended)
            {
                return;
            }

            _suspended = suspended;

            // 止めていた間の目標の動きを 1 フレームの速さとして読むと、戻った直後に先読みが大きく振れる。
            _hasLastTarget = false;
            _targetVelocity = NumericsVector3.Zero;

            // 止めていた間に進めなかった揺れやパンチを、戻った後に古いまま出さない。
            if (!suspended)
            {
                Feeler.Reset();
                _lastFeel = CameraFeelSample.Zero;
            }
        }

        // カメラは目標が動いた後に置くので、LateUpdate で進める。ポーズ (timeScale 0) の間はカメラも止める。
        private void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        internal void Tick(float deltaSeconds)
        {
            if (_suspended || _target == null)
            {
                return;
            }

            if (TargetLost())
            {
                Debug.LogWarning(CameraRigLog.TargetDestroyed(), this);
                Unfollow();
                return;
            }

            var dt = deltaSeconds > 0f && !float.IsInfinity(deltaSeconds) ? deltaSeconds : 0f;
            var target = _target();
            if (!IsFinite(target))
            {
                return;
            }

            var camera = BindCamera();
            if (camera == null)
            {
                return;
            }

            var follow = Follower;
            var firstCapture = !follow.IsPlaced;
            if (_hasLastTarget && dt > 0f)
            {
                _targetVelocity = (target - _lastTarget) / dt;
            }

            _lastTarget = target;
            _hasLastTarget = true;

            var motionScale = MotionScale();
            var focus = follow.Step(target, _targetVelocity, dt, motionScale);
            var feel = Feeler.Tick(dt, ReadFeelInput(), motionScale);
            _lastFeel = feel;

            if (firstCapture)
            {
                Debug.Log(CameraRigLog.Acquired(ToUnity(target), camera.name), this);
            }

            Apply(focus, feel);
        }

        private void Restart()
        {
            Follower.Reset();
            Feeler.Reset();
            _lastFeel = CameraFeelSample.Zero;
            _hasLastTarget = false;
            _targetVelocity = NumericsVector3.Zero;
        }

        private bool TargetLost()
        {
            return _followsTransform && _followedTransform == null;
        }

        private float MotionScale()
        {
            var scale = _accessibility.MotionScale;
            return scale < 0f ? 0f : scale > 1f ? 1f : scale;
        }

        private CameraFeelInput ReadFeelInput()
        {
            if (_feelInput != null)
            {
                return _feelInput();
            }

            var velocity = ToUnity(_targetVelocity);
            var right = _lookRotation * Vector3.right;
            var horizontal = new Vector3(velocity.x, 0f, velocity.z);
            return new CameraFeelInput(horizontal.magnitude, Vector3.Dot(horizontal, right), 0f, false, 0f);
        }

        private Camera BindCamera()
        {
            var camera = _camera != null ? _camera : GetComponent<Camera>();
            if (camera == null)
            {
                if (!_warnedNoCamera)
                {
                    _warnedNoCamera = true;
                    Debug.LogWarning(CameraRigLog.NoCamera(name), this);
                }

                return null;
            }

            if (camera != _boundCamera)
            {
                _boundCamera = camera;
                if (!_baseFovExplicit)
                {
                    _baseFov = camera.fieldOfView;
                }

                _lookRotation = camera.transform.rotation;
            }

            return camera;
        }

        private void Apply(NumericsVector3 focus, CameraFeelSample feel)
        {
            var camera = BindCamera();
            if (camera == null)
            {
                return;
            }

            var focusPoint = ToUnity(focus);
            var basePosition = focusPoint + _offset;
            var toFocus = focusPoint - basePosition;

            // ずれが 0 だと向く先が決まらないので、前の向きのまま置く。
            if (toFocus.sqrMagnitude > 1e-8f)
            {
                _lookRotation = Quaternion.LookRotation(toFocus, Vector3.up);
            }

            var rotationOffset = ToUnity(feel.RotationOffset);
            var rotation = _lookRotation
                * Quaternion.Euler(rotationOffset)
                * Quaternion.AngleAxis(feel.Roll, Vector3.forward);
            var position = basePosition + (_lookRotation * ToUnity(feel.PositionOffset));

            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = Mathf.Clamp(_baseFov + feel.FovBoost, 1f, 179f);
        }

        private void LoadModels()
        {
            if (_follow != null && _feel != null)
            {
                return;
            }

            var missing = new List<string>();
            if (_follow == null)
            {
                var spec = ReadSpec(_followTuning, CameraFollowJson.ResourcePath, CameraFollowJson.Parse, CameraFollowSpec.Default, missing, out _followSource);
                _follow = new CameraFollowModel(spec);
            }

            if (_feel == null)
            {
                var spec = ReadSpec(_feelTuning, CameraFeelJson.ResourcePath, CameraFeelJson.Parse, CameraFeelSpec.Default, missing, out _feelSource);
                _feel = new CameraFeelModel(spec);
            }

            if (missing.Count > 0 && !_warnedMissingTuning)
            {
                _warnedMissingTuning = true;
                Debug.LogWarning(CameraRigLog.MissingTuning(missing), this);
            }

            Debug.Log(CameraRigLog.Tuning(_followSource, _feelSource), this);
        }

        private T ReadSpec<T>(
            AssetOverride<TextAsset> field, string resourcePath, Func<string, string, T> parse, T fallback, List<string> missing, out string source)
            where T : class
        {
            string text;
            string sourceName;
            if (field.IsSet)
            {
                text = field.Asset.text;
                sourceName = field.Asset.name;
                source = "'" + sourceName + "'";
            }
            else
            {
                var asset = Resources.Load<TextAsset>(resourcePath);
                if (asset == null)
                {
                    missing.Add(resourcePath);
                    source = DefaultsSource;
                    return fallback;
                }

                text = asset.text;
                Resources.UnloadAsset(asset);
                sourceName = "Resources/" + resourcePath + ".json";
                source = "Resources/" + resourcePath;
            }

            try
            {
                return parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 誤りでカメラを止めず、既定の値で続けて誤りの場所をログに残す。
                Debug.LogError(CameraRigLog.TuningRejected(e.Message), this);
                source = DefaultsSource;
                return fallback;
            }
        }

        private static bool IsFinite(NumericsVector3 value)
        {
            return IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z);
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static Vector3 ToUnity(NumericsVector3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        private static NumericsVector3 ToNumerics(Vector3 value)
        {
            return new NumericsVector3(value.x, value.y, value.z);
        }
    }

    internal static class CameraRigLog
    {
        public const string Tag = CameraRig.LogTag;

        public static string Tuning(string followSource, string feelSource)
        {
            return Tag + " tuning follow=" + followSource + " feel=" + feelSource;
        }

        public static string MissingTuning(IReadOnlyList<string> resourcePaths)
        {
            return Tag + " no tuning JSON in the field or at Resources/" + string.Join(", Resources/", resourcePaths) + "; using the built-in defaults";
        }

        public static string TuningRejected(string message)
        {
            return Tag + " " + message + "; using the built-in defaults";
        }

        public static string Acquired(Vector3 target, string cameraName)
        {
            return Tag + " following target at " + Vector(target) + " camera='" + cameraName + "'";
        }

        public static string Snapped(Vector3 target)
        {
            return Tag + " snapped to " + Vector(target);
        }

        public static string Punched(Vector3 direction, float strength)
        {
            return Tag + " punch direction=" + Vector(direction) + " strength=" + Number(strength);
        }

        public static string TargetDestroyed()
        {
            return Tag + " the followed target was destroyed; the camera stays where it is";
        }

        public static string NoCamera(string rigName)
        {
            return Tag + " no Camera on '" + rigName + "'; set the camera reference or put the rig on a Camera";
        }

        private static string Vector(Vector3 value)
        {
            return "(" + Number(value.x) + ", " + Number(value.y) + ", " + Number(value.z) + ")";
        }

        private static string Number(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
