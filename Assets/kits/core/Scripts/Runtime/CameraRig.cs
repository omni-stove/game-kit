using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using GameKit.World;
using UnityEngine;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Runtime
{
    // 追従と手触りと引きの計算は CameraFollowModel・CameraFeelModel・CameraFramingModel が持ち、ここは目標を読んで Camera に書くことだけを受け持つ。
    [DisallowMultipleComponent]
    public sealed class CameraRig : MonoBehaviour
    {
        public const string LogTag = "[CameraRig]";

        public const string DefaultsSource = "built-in defaults";

        public const string GivenSource = "given in code";

        public static readonly Vector3 DefaultOffset = new Vector3(0f, 3f, -6f);

        [SerializeField, Tooltip("追従の半減時間・デッドゾーン・先読み・遅れの上限の JSON。空なら Resources/" + CameraFollowJson.ResourcePath + " から読み、それも無ければ既定の値で動かす")]
        private AssetOverride<TextAsset> _followTuning;

        [SerializeField, Tooltip("速さで変わる FOV・傾き・パンチ・歩きの揺れの JSON。空なら Resources/" + CameraFeelJson.ResourcePath + " から読み、それも無ければ既定の値で動かす")]
        private AssetOverride<TextAsset> _feelTuning;

        [SerializeField, Tooltip("自分と対象をまとめて収める距離・高さ・画面の端の余白・引く段の JSON。空なら Resources/" + CameraFramingJson.ResourcePath + " から読み、それも無ければ既定の値で動かす")]
        private AssetOverride<TextAsset> _framingTuning;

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
        private CameraFramingModel _framing;
        private string _framingSource;
        private bool _warnedMissingFramingTuning;

        private Func<NumericsVector3> _target;
        private Func<IReadOnlyList<NumericsVector3>> _groupTargets;
        private Func<NumericsVector3> _groupFacing;
        private float _areaHalfWidth = float.PositiveInfinity;
        private float _areaHalfDepth = float.PositiveInfinity;
        private bool _groupPlaced;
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

        public CameraFramingSpec FramingSpec => Framer.Spec;

        // 引きの data は FollowGroup で初めて要るときに読むので、FollowSource・FeelSource とは別に読む。
        public string FramingSource
        {
            get
            {
                LoadFraming();
                return _framingSource;
            }
        }

        public bool HasTarget => _target != null;

        public bool FollowsGroup => _groupTargets != null;

        public bool IsSuspended => _suspended;

        public Vector3 Focus => Follower.Focus.ToUnity();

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

        public TextAsset FramingTuning
        {
            get => _framingTuning.Asset;
            set
            {
                _framingTuning = value;
                _framing = null;
                _framingSource = null;
            }
        }

        public Vector3 Offset
        {
            get => _offset;
            set
            {
                if (!WorldGeometry.IsFinite(value.ToNumerics()))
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

        private CameraFramingModel Framer
        {
            get
            {
                LoadFraming();
                return _framing;
            }
        }

        // feelInput が null なら、目標の動きから速さと横の速さだけを求める。歩きの位相が分からないので、接地していないものとして揺らさない。
        public void Follow(Func<NumericsVector3> target, Func<CameraFeelInput> feelInput = null)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _feelInput = feelInput;
            _followedTransform = null;
            _followsTransform = false;
            ClearGroup();
            Restart();
        }

        // own と targets の足元を毎フレーム読み、自分の後ろから自分と対象の全部が画面の端の余白の内側に入るまで引いて置く。
        // 追従の遅れと先読みは使わず、FOV・傾き・パンチの手触りは own の動きから足す。1 点を追う作りに戻すには Follow を呼ぶ。
        // ownFacing は自分と対象の真ん中が重なったときの後ろを決める向きで、null ならカメラの今の向きを使う。
        // areaHalfWidth・areaHalfDepth は原点を真ん中にした床の半分の広さで、カメラをその内側に留める。
        public void FollowGroup(
            Func<NumericsVector3> own,
            Func<IReadOnlyList<NumericsVector3>> targets,
            Func<NumericsVector3> ownFacing = null,
            float areaHalfWidth = float.PositiveInfinity,
            float areaHalfDepth = float.PositiveInfinity)
        {
            if (own == null)
            {
                throw new ArgumentNullException(nameof(own));
            }

            if (targets == null)
            {
                throw new ArgumentNullException(nameof(targets));
            }

            if (!(areaHalfWidth >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(areaHalfWidth), areaHalfWidth, nameof(areaHalfWidth) + " must be 0 or more");
            }

            if (!(areaHalfDepth >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(areaHalfDepth), areaHalfDepth, nameof(areaHalfDepth) + " must be 0 or more");
            }

            Follow(own);
            _groupTargets = targets;
            _groupFacing = ownFacing;
            _areaHalfWidth = areaHalfWidth;
            _areaHalfDepth = areaHalfDepth;
        }

        // 引きの値を、欄の JSON や Resources でなくゲームの調整 data から渡す。ゲームが自分の data の書き方を変えずに、同じ値でこのカメラを動かせるようにするため。
        // 次の Tick から効き、FramingTuning を入れ直すまで欄の JSON も Resources も読まない。
        public void UseFraming(CameraFramingSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _framing = new CameraFramingModel(spec);
            _framingSource = GivenSource;
            Debug.Log(CameraRigLog.FramingTuning(_framingSource), this);
        }

        // 追従の値を、欄の JSON や Resources でなくゲームの調整 data から渡す。UseFraming と同じく、ゲームが自分の data の書き方を変えずにこのカメラを動かせるようにするため。
        // 次の Tick から効き、焦点は今の目標へ置き直す。FollowTuning を入れ直すまで欄の JSON も Resources も読まない。
        public void UseFollow(CameraFollowSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _follow = new CameraFollowModel(spec);
            _followSource = GivenSource;
            _hasLastTarget = false;
            _targetVelocity = NumericsVector3.Zero;
            Debug.Log(CameraRigLog.FollowTuning(_followSource), this);
        }

        public void Follow(Transform target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            Follow(() => target.position.ToNumerics());
            _followedTransform = target;
            _followsTransform = true;
        }

        public void Unfollow()
        {
            _target = null;
            _feelInput = null;
            _followedTransform = null;
            _followsTransform = false;
            ClearGroup();
            Restart();
        }

        public void Punch(Vector3 direction, float strength)
        {
            Feeler.Punch(direction.ToNumerics(), strength);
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
            if (!WorldGeometry.IsFinite(target))
            {
                return false;
            }

            Follower.Snap(target);
            Feeler.Reset();
            _lastFeel = CameraFeelSample.Zero;
            _lastTarget = target;
            _hasLastTarget = true;
            _targetVelocity = NumericsVector3.Zero;
            Debug.Log(CameraRigLog.Snapped(target.ToUnity()), this);

            if (!_suspended)
            {
                if (_groupTargets == null)
                {
                    Apply(Follower.Focus, _lastFeel);
                }
                else
                {
                    var camera = BindCamera();
                    if (camera != null && TryFrameGroup(target, camera, out var framed, out _))
                    {
                        Write(camera, framed.Position.ToUnity(), framed.Rotation.ToUnity(), _lastFeel);
                    }
                }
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
            if (!WorldGeometry.IsFinite(target))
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
            if (_groupTargets != null)
            {
                if (!TryFrameGroup(target, camera, out var framed, out var targetCount))
                {
                    return;
                }

                var groupFeel = Feeler.Tick(dt, ReadFeelInput(), motionScale);
                _lastFeel = groupFeel;
                if (!_groupPlaced)
                {
                    _groupPlaced = true;
                    Debug.Log(CameraRigLog.GroupAcquired(target.ToUnity(), targetCount, camera.name), this);
                }

                Write(camera, framed.Position.ToUnity(), framed.Rotation.ToUnity(), groupFeel);
                return;
            }

            var focus = follow.Step(target, _targetVelocity, dt, motionScale);
            var feel = Feeler.Tick(dt, ReadFeelInput(), motionScale);
            _lastFeel = feel;

            if (firstCapture)
            {
                Debug.Log(CameraRigLog.Acquired(target.ToUnity(), camera.name), this);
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
            _groupPlaced = false;
        }

        private void ClearGroup()
        {
            _groupTargets = null;
            _groupFacing = null;
            _areaHalfWidth = float.PositiveInfinity;
            _areaHalfDepth = float.PositiveInfinity;
        }

        // 対象の一覧が無いか、どれかの点が有限でないフレームは、カメラを前の置き場所のまま残す。
        private bool TryFrameGroup(NumericsVector3 own, Camera camera, out CameraPose pose, out int targetCount)
        {
            pose = default;
            var targets = _groupTargets();
            targetCount = targets?.Count ?? 0;
            if (targets == null)
            {
                return false;
            }

            for (var i = 0; i < targets.Count; i++)
            {
                if (!WorldGeometry.IsFinite(targets[i]))
                {
                    return false;
                }
            }

            var facing = _groupFacing != null ? _groupFacing() : (_lookRotation * Vector3.forward).ToNumerics();
            pose = Framer.Frame(own, facing, targets, _baseFov, camera.aspect, _areaHalfWidth, _areaHalfDepth);
            return true;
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

            var velocity = _targetVelocity.ToUnity();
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

            var focusPoint = focus.ToUnity();
            var basePosition = focusPoint + _offset;
            var toFocus = focusPoint - basePosition;

            // ずれが 0 だと向く先が決まらないので、前の向きのまま置く。
            var lookRotation = toFocus.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(toFocus, Vector3.up) : _lookRotation;
            Write(camera, basePosition, lookRotation, feel);
        }

        private void Write(Camera camera, Vector3 basePosition, Quaternion lookRotation, CameraFeelSample feel)
        {
            _lookRotation = lookRotation;
            var rotationOffset = feel.RotationOffset.ToUnity();
            var rotation = _lookRotation
                * Quaternion.Euler(rotationOffset)
                * Quaternion.AngleAxis(feel.Roll, Vector3.forward);
            var position = basePosition + (_lookRotation * feel.PositionOffset.ToUnity());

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

        // 1 点を追うだけのゲームに引きの data が無いという警告を出さないよう、LoadModels とは別に、要るときだけ読む。
        private void LoadFraming()
        {
            if (_framing != null)
            {
                return;
            }

            var missing = new List<string>();
            var spec = ReadSpec(_framingTuning, CameraFramingJson.ResourcePath, CameraFramingJson.Parse, CameraFramingSpec.Default, missing, out _framingSource);
            _framing = new CameraFramingModel(spec);
            if (missing.Count > 0 && !_warnedMissingFramingTuning)
            {
                _warnedMissingFramingTuning = true;
                Debug.LogWarning(CameraRigLog.MissingTuning(missing), this);
            }

            Debug.Log(CameraRigLog.FramingTuning(_framingSource), this);
        }

        private T ReadSpec<T>(
            AssetOverride<TextAsset> field, string resourcePath, Func<string, string, T> parse, T fallback, List<string> missing, out string source)
            where T : class
        {
            var content = TuningAssets.Read(field.Asset, resourcePath);
            var read = field.IsSet ? "'" + content.Name + "'" : "Resources/" + resourcePath;
            var spec = ContentSourceReader.ReadOr(content, parse, fallback, (problem, detail) =>
            {
                read = DefaultsSource;
                if (problem == ContentSourceProblem.Rejected)
                {
                    // 誤りでカメラを止めず、既定の値で続けて誤りの場所をログに残す。
                    Debug.LogError(CameraRigLog.TuningRejected(detail), this);
                }
                else
                {
                    missing.Add(resourcePath);
                }
            });
            source = read;
            return spec;
        }
    }

    internal static class CameraRigLog
    {
        public const string Tag = CameraRig.LogTag;

        public static string Tuning(string followSource, string feelSource)
        {
            return Tag + " tuning follow=" + followSource + " feel=" + feelSource;
        }

        public static string FramingTuning(string framingSource)
        {
            return Tag + " tuning framing=" + framingSource;
        }

        public static string FollowTuning(string followSource)
        {
            return Tag + " tuning follow=" + followSource;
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

        public static string GroupAcquired(Vector3 own, int targetCount, string cameraName)
        {
            return Tag + " framing own at " + Vector(own) + " with " + targetCount.ToString(CultureInfo.InvariantCulture)
                + " targets camera='" + cameraName + "'";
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
