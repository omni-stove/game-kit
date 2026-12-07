using System;
using System.Linq;
using GameKit.Core;
using GameKit.World;
using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えたモデルが人型の Animator を持つときに付け、ゲームが渡す速さと接地で足を運び、段差の高さの変わり目で腰を沿わせる。
    // shooter の CharacterStride・CharacterStepSmoothing は shooter の CharacterAnimator に結び付いていて使えないので、
    // その下にある StridePose・StepHeightTracker・HumanLegs・BoneTurns で同じことをする。
    [DisallowMultipleComponent]
    public sealed class HumanFigure : MonoBehaviour
    {
        public const string DefaultSpeedParameter = "Speed";
        public const string DefaultStrideRateParameter = "StrideRate";
        public const string DefaultGroundedParameter = "Grounded";

        public const float DefaultSharpness = 12f;
        public const float DefaultHipShare = 0.6f;

        // これより小さい足の向きは回さない。0 にすると、止まっている間も骨を毎フレーム書き換える。
        private const float _minLegDegrees = 0.1f;

        public const string LogTag = "[HumanFigure]";

        [SerializeField, Min(0.01f), Tooltip("速さと足の向きを実際へ寄せる速さ (1/秒)。大きいほど速い")]
        private float _sharpness = DefaultSharpness;

        [SerializeField, Range(0f, 1f), Tooltip("足を進む向きへ向ける角度のうち、腰を回す割合。残りは腿を回す")]
        private float _hipShare = DefaultHipShare;

        [SerializeField]
        private Animator _animator;

        [SerializeField, Tooltip("歩く速さの混ぜ具合 (止まる 0・歩く 1・走る 2・速く走る 3) を渡す float の引数名。Animator Controller に無いか空なら渡さない")]
        private string _speedParameter = DefaultSpeedParameter;

        [SerializeField, Tooltip("足を運ぶ再生の速さの倍率 (後ずさりは負) を渡す float の引数名。Animator Controller に無いか空なら渡さない")]
        private string _strideRateParameter = DefaultStrideRateParameter;

        [SerializeField, Tooltip("地面に着いているかを渡す bool の引数名。Animator Controller に無いか空なら渡さない")]
        private string _groundedParameter = DefaultGroundedParameter;

        [SerializeField, Tooltip("歩幅・段差の追い方・止まっているとみなす速さ。空ならキットの既定値")]
        private HumanFigureSettings _settings;

        private readonly BoneTurns _turns = new BoneTurns();
        private StepHeightTracker _tracker;
        private bool _resolved;
        private bool _warned;
        private StrideSpec _strideSpec = StrideSpec.Default;
        private StepHeightSpec _stepHeightSpec = StepHeightSpec.Default;
        private float _stillSpeed = HumanFigureSettings.DefaultStillSpeed;
        private Animator _bound;
        private HumanLegs _legs;
        private Transform _waist;
        private bool _hasSpeed;
        private bool _hasRate;
        private bool _hasGrounded;
        private bool _parametersChecked;
        private int _speedHash;
        private int _rateHash;
        private int _groundedHash;
        private Vector3 _velocity;
        private Vector3 _smoothed;
        private bool _grounded;
        private bool _backward;
        private float _legDegrees;

        public Animator Animator => _animator;

        public string SpeedParameter
        {
            get => _speedParameter;
            set
            {
                _speedParameter = value;
                _parametersChecked = false;
            }
        }

        public string StrideRateParameter
        {
            get => _strideRateParameter;
            set
            {
                _strideRateParameter = value;
                _parametersChecked = false;
            }
        }

        public string GroundedParameter
        {
            get => _groundedParameter;
            set
            {
                _groundedParameter = value;
                _parametersChecked = false;
            }
        }

        public float LegDegrees => _legDegrees;

        public float Lift { get; private set; }

        public HumanFigureSettings Settings => _settings;

        public StrideSpec StrideSpec
        {
            get
            {
                EnsureResolved();
                return _strideSpec;
            }
        }

        public StepHeightSpec StepHeightSpec
        {
            get
            {
                EnsureResolved();
                return _stepHeightSpec;
            }
        }

        // これより遅い動き (m/秒) は止まっているとみなす。
        public float StillSpeed
        {
            get
            {
                EnsureResolved();
                return _stillSpeed;
            }
        }

        // null なら既定値に戻す。追っている段差の高さは新しい値で追い直す。
        public void Configure(HumanFigureSettings settings)
        {
            _settings = settings;
            _resolved = false;
            _warned = false;
            _tracker = null;
        }

        // 人型の Animator が無いモデルには付けず、null を返す。
        public static HumanFigure AttachIfHuman(GameObject body)
        {
            if (body == null)
            {
                return null;
            }

            var animator = body.GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman)
            {
                return null;
            }

            var figure = body.GetComponent<HumanFigure>();
            if (figure == null)
            {
                figure = body.AddComponent<HumanFigure>();
            }

            figure._animator = animator;
            return figure;
        }

        // Game の動き (ワールドの速度と接地) を渡す。見た目の位置は刻みでしか動かないので、位置の差から速さを出さない。
        public void Drive(Vector3 velocity, bool grounded)
        {
            _velocity = WorldGeometry.IsFinite(velocity.ToNumerics()) ? velocity : Vector3.zero;
            _grounded = grounded;
        }

        private void OnDisable()
        {
            _turns.Restore();
            _tracker?.Reset();
            Lift = 0f;
        }

        // Animator が値を読む前に書く。
        private void Update()
        {
            if (!Bind() || !(Time.deltaTime > 0f))
            {
                return;
            }

            var horizontal = new Vector3(_velocity.x, 0f, _velocity.z);
            var blend = 1f - Mathf.Exp(-_sharpness * Time.deltaTime);
            _smoothed = Vector3.Lerp(_smoothed, _grounded ? horizontal : Vector3.zero, blend);
            var local = transform.InverseTransformDirection(_smoothed);
            var still = _smoothed.magnitude < StillSpeed;
            var stride = StridePose.For(StrideSpec, still ? 0f : local.x, still ? 0f : local.z, _backward);
            _backward = stride.Backward;
            _legDegrees = Mathf.Lerp(_legDegrees, stride.LegDegrees, blend);

            if (_hasSpeed)
            {
                _animator.SetFloat(_speedHash, stride.Blend);
            }

            if (_hasRate)
            {
                _animator.SetFloat(_rateHash, stride.Rate);
            }

            if (_hasGrounded)
            {
                _animator.SetBool(_groundedHash, _grounded);
            }
        }

        // Animator が骨を書いた後に回す。
        private void LateUpdate()
        {
            _turns.Restore();
            Lift = 0f;
            if (!Bind())
            {
                return;
            }

            if (Mathf.Abs(_legDegrees) >= _minLegDegrees)
            {
                var hips = Quaternion.AngleAxis(_legDegrees * _hipShare, transform.up);
                var thigh = Quaternion.AngleAxis(_legDegrees * (1f - _hipShare), transform.up);
                _turns.Turn(_legs.Hips, hips);
                _turns.Turn(_waist, Quaternion.Inverse(hips));
                _turns.Turn(_animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), thigh);
                _turns.Turn(_animator.GetBoneTransform(HumanBodyBones.RightUpperLeg), thigh);
            }

            // 宙にいる間の高さの変わりは段差ではないので追わず、着いたところで合わせ直す。
            if (!_grounded || !(Time.deltaTime > 0f))
            {
                _tracker?.Reset();
                return;
            }

            _tracker ??= new StepHeightTracker(StepHeightSpec);
            var target = transform.position.y;
            var height = _tracker.Track(target, Time.deltaTime);
            Lift = height - target;
            _legs.MoveHips(Vector3.up * Lift, transform.forward);
        }

        private void OnValidate()
        {
            _resolved = false;
            _warned = false;
            _tracker = null;
            _parametersChecked = false;
        }

        private void EnsureResolved()
        {
            if (_resolved)
            {
                return;
            }

            _resolved = true;
            _strideSpec = StrideSpec.Default;
            _stepHeightSpec = StepHeightSpec.Default;
            _stillSpeed = HumanFigureSettings.DefaultStillSpeed;
            if (_settings == null)
            {
                return;
            }

            try
            {
                var stride = _settings.ToStrideSpec();
                var stepHeight = _settings.ToStepHeightSpec();
                var stillSpeed = _settings.ToStillSpeed();
                _strideSpec = stride;
                _stepHeightSpec = stepHeight;
                _stillSpeed = stillSpeed;
            }
            catch (InvalidOperationException e)
            {
                // 誤った設定で足を止めず、既定値で歩かせて一度だけ知らせる。
                if (!_warned)
                {
                    _warned = true;
                    Debug.LogWarning($"{LogTag} '{name}' uses the built-in defaults: {e.Message}", this);
                }
            }
        }

        private bool Bind()
        {
            if (_animator == null || !_animator.isActiveAndEnabled || !_animator.isInitialized)
            {
                return false;
            }

            if (_animator != _bound)
            {
                _turns.Restore();
                _tracker?.Reset();
                _bound = _animator;
                _legs = HumanLegs.Bind(_animator);
                _waist = HumanTorso.AboveLegs(_animator).FirstOrDefault();
                _parametersChecked = false;
            }

            // 引数名を変えただけで Bind し直すと、回していた骨と追っていた段差の高さを捨ててしまうので、引数だけ探し直す。
            if (!_parametersChecked)
            {
                _parametersChecked = true;
                var parameters = _animator.parameters;
                _hasSpeed = Find(parameters, _speedParameter, AnimatorControllerParameterType.Float, out _speedHash);
                _hasRate = Find(parameters, _strideRateParameter, AnimatorControllerParameterType.Float, out _rateHash);
                _hasGrounded = Find(parameters, _groundedParameter, AnimatorControllerParameterType.Bool, out _groundedHash);
            }

            return _legs != null;
        }

        // 差し替えたモデルの Animator Controller に、この名前とこの型の値があるときだけ書く。無い値に書くと毎フレーム警告が出るため。
        private static bool Find(AnimatorControllerParameter[] parameters, string parameterName, AnimatorControllerParameterType type, out int hash)
        {
            hash = 0;
            if (string.IsNullOrEmpty(parameterName))
            {
                return false;
            }

            var target = Animator.StringToHash(parameterName);
            hash = target;
            return parameters.Any(p => p.nameHash == target && p.type == type);
        }
    }
}
