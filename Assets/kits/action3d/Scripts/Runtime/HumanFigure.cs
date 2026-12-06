using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 差し替えた自機のモデルが人型の Animator を持つときに付け、走る速さと向きで足を運び、段差の高さの変わり目で腰を沿わせる。
    // shooter の CharacterStride・CharacterStepSmoothing は shooter の CharacterAnimator に結び付いていて使えないので、
    // その下にある core の StridePose・StepHeightTracker・HumanLegs・BoneTurns で同じことをする。
    [DisallowMultipleComponent]
    public sealed class HumanFigure : MonoBehaviour
    {
        // 差し替えたモデルの Animator Controller に、この名前の値があれば書く。無ければ書かない。
        public const string SpeedParameter = "Speed";
        public const string StrideRateParameter = "StrideRate";
        public const string GroundedParameter = "Grounded";

        public const float DefaultSharpness = 12f;
        public const float DefaultHipShare = 0.6f;

        // これより小さい足の向きは回さない。0 にすると、止まっている間も骨を毎フレーム書き換える。
        private const float _minLegDegrees = 0.1f;

        // これより遅い動きは止まっているとみなす。
        private const float _stillSpeed = 0.05f;

        private static readonly int _speedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int _rateHash = Animator.StringToHash(StrideRateParameter);
        private static readonly int _groundedHash = Animator.StringToHash(GroundedParameter);

        [SerializeField, Min(0.01f), Tooltip("速さと足の向きを実際へ寄せる速さ (1/秒)。大きいほど速い")]
        private float _sharpness = DefaultSharpness;

        [SerializeField, Range(0f, 1f), Tooltip("足を進む向きへ向ける角度のうち、腰を回す割合。残りは腿を回す")]
        private float _hipShare = DefaultHipShare;

        [SerializeField]
        private Animator _animator;

        private readonly BoneTurns _turns = new BoneTurns();
        private StepHeightTracker _tracker;
        private Animator _bound;
        private HumanLegs _legs;
        private Transform _waist;
        private bool _hasSpeed;
        private bool _hasRate;
        private bool _hasGrounded;
        private Vector3 _velocity;
        private Vector3 _smoothed;
        private bool _grounded;
        private bool _backward;
        private float _legDegrees;

        public Animator Animator => _animator;

        public float LegDegrees => _legDegrees;

        public float Lift { get; private set; }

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
            _velocity = IsFinite(velocity) ? velocity : Vector3.zero;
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
            var still = _smoothed.magnitude < _stillSpeed;
            var stride = StridePose.For(StrideSpec.Default, still ? 0f : local.x, still ? 0f : local.z, _backward);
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

            _tracker ??= new StepHeightTracker(StepHeightSpec.Default);
            var target = transform.position.y;
            var height = _tracker.Track(target, Time.deltaTime);
            Lift = height - target;
            _legs.MoveHips(Vector3.up * Lift, transform.forward);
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
                var parameters = _animator.parameters;
                _hasSpeed = parameters.Any(p => p.nameHash == _speedHash && p.type == AnimatorControllerParameterType.Float);
                _hasRate = parameters.Any(p => p.nameHash == _rateHash && p.type == AnimatorControllerParameterType.Float);
                _hasGrounded = parameters.Any(p => p.nameHash == _groundedHash && p.type == AnimatorControllerParameterType.Bool);
            }

            return _legs != null;
        }

        private static bool IsFinite(Vector3 v)
        {
            return !(float.IsNaN(v.x) || float.IsInfinity(v.x) || float.IsNaN(v.y) || float.IsInfinity(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.z));
        }
    }
}
