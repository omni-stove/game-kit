using System;
using GameKit.Core;
using UnityEngine;
using NQuaternion = System.Numerics.Quaternion;
using NVector3 = System.Numerics.Vector3;

namespace GameKit.Runtime
{
    // Animator が骨を書いたあとに当てる必要があり、LateUpdate どうしの順は Script Execution Order 次第で崩れるので、
    // 自分では更新せず、使う側が Animator の評価の後に Apply を呼ぶ。
    // リグの根 (この Transform) の高さを、アニメーションが足を着ける床の高さとみなす。
    [DisallowMultipleComponent]
    public sealed class FootPlacementRig : MonoBehaviour
    {
        public const string LogTag = "[FootPlacement]";

        public const int LeftFoot = 0;
        public const int RightFoot = 1;

        private const int _footCount = 2;

        // 自分のコライダーを読み飛ばしてもその先の地面を拾えるだけの数。
        private const int _hitBufferSize = 16;

        // これより目標がずれない脚は、IK の丸めで骨がアニメーションから揺れないよう書かない。
        private const float _untouchedDistance = 1e-5f;

        private const float _untouchedTiltW = 0.9999999f;

        private const float _minPoleOffset = 1e-4f;

        [SerializeField, Tooltip("足の接地と階段の着地点の調整値、地面のレイヤー、骨のパス")]
        private FootPlacementSettings _settings;

        [SerializeField, Tooltip("この下のコライダーは地面として当てない。空ならこの Transform の下を除く")]
        private Transform _ignoredCollidersRoot;

        private readonly RaycastHit[] _hits = new RaycastHit[_hitBufferSize];
        private readonly Leg[] _legs = { new Leg(), new Leg() };
        private readonly Vector3[] _animatedFeet = new Vector3[_footCount];
        private readonly Quaternion[] _animatedFootRotations = new Quaternion[_footCount];
        private readonly FootGroundHit[] _groundHits = new FootGroundHit[_footCount];
        private readonly Vector3[] _targets = new Vector3[_footCount];
        private readonly Quaternion[] _tilts = new Quaternion[_footCount];
        private readonly TwoBoneIkResult[] _solved = new TwoBoneIkResult[_footCount];
        private readonly bool[] _bends = new bool[_footCount];

        private Transform _pelvis;
        private bool _resolved;
        private bool _disabled;
        private bool _warned;
        private FootPlacementSpec _spec = FootPlacementSpec.Default;
        private StairStepSpec _stairSpec = StairStepSpec.Default;
        private FootGroundSolver _solver;
        private StairStepPlanner _planner;
        private VisualHeightFollower _follower;
        private float[] _probeHeights;
        private float _weight;
        private float _phaseSpeedScale = 1f;
        private float _pelvisDrop;
        private float _clock;
        private bool _hasLastRoot;
        private Vector3 _lastRootPosition;
        private Vector3 _bodyVelocity;

        public FootPlacementSettings Settings => _settings;

        public Transform IgnoredCollidersRoot
        {
            get => _ignoredCollidersRoot;
            set => _ignoredCollidersRoot = value;
        }

        // 骨が揃わない、または設定が不正で IK を切っているか。
        public bool IsDisabled
        {
            get
            {
                EnsureResolved();
                return _disabled;
            }
        }

        // 設定の速さで寄せた後の、いま当てている重み。
        public float Weight => _weight;

        // 遊脚が踏面へ届くよう、使う側が Animator.speed に掛けるアニメーションの速さの倍率。
        public float PhaseSpeedScale => _phaseSpeedScale;

        // 最後の Apply で腰を下げた量 (m)。
        public float PelvisDrop => _pelvisDrop;

        public void Configure(FootPlacementSettings settings)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _resolved = false;
            _warned = false;
            ResetState();
        }

        public void ResetState()
        {
            _weight = 0f;
            ClearMotion();
            _follower?.Clear();
        }

        public bool SolvesAt(float cameraDistance)
        {
            EnsureResolved();
            return _spec.SolvesAt(cameraDistance);
        }

        // 当たり判定の体の高さが段ごとに跳んでも、使う側がリグの根をこの量だけ上下させて見た目を滑らかに追わせる。
        public float VisualHeightOffset(float bodyHeight, bool grounded, float deltaSeconds)
        {
            EnsureResolved();
            _follower.Step(bodyHeight, grounded, deltaSeconds);
            return _follower.Offset;
        }

        public void Apply(float deltaSeconds, float weight)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            SpecGuard.Fraction(weight, nameof(weight));
            EnsureResolved();
            if (!_disabled && !BonesAlive())
            {
                Disable("骨が破棄されました");
            }

            if (_disabled)
            {
                _weight = 0f;
                ClearMotion();
                return;
            }

            _weight = _solver.StepWeight(_weight, weight, deltaSeconds);
            if (!(_weight > 0f))
            {
                ClearMotion();
                return;
            }

            var continuing = _hasLastRoot;
            // 時計はアニメーションの時間で進める。前フレームの倍率で Animator が進んだので、弧と着地の時刻が位相に合う。
            _clock += deltaSeconds * _phaseSpeedScale;
            TrackBody(deltaSeconds);
            try
            {
                Solve(continuing);
            }
            catch (ArgumentException e)
            {
                // 骨の長さが 0 などリグが IK に向かないときは、毎フレーム例外を出すより切って一度だけ知らせる。
                Disable(e.Message);
                _weight = 0f;
                ClearMotion();
            }
        }

        private void OnValidate()
        {
            _resolved = false;
            _warned = false;
        }

        private void Solve(bool continuing)
        {
            var root = transform;
            var floor = root.position.y;
            for (var i = 0; i < _footCount; i++)
            {
                var foot = _legs[i].Foot;
                _animatedFeet[i] = foot.position;
                _animatedFootRotations[i] = foot.rotation;
            }

            var speedScale = 1f;
            for (var i = 0; i < _footCount; i++)
            {
                var scale = UpdateSwing(i, floor, continuing);
                if (Math.Abs(scale - 1f) > Math.Abs(speedScale - 1f))
                {
                    speedScale = scale;
                }

                // 弧で運ぶ足は足元の地面に合わせると蹴上げを越えるときに跳ぶので、腰を下げる量にも数えない。
                _groundHits[i] = _legs[i].OnArc ? FootGroundHit.None : CastFoot(_animatedFeet[i], floor);
            }

            _phaseSpeedScale = 1f + ((speedScale - 1f) * _weight);

            var pose = _solver.Solve(
                floor,
                ToNumerics(_animatedFeet[LeftFoot]),
                _groundHits[LeftFoot],
                ToNumerics(_animatedFeet[RightFoot]),
                _groundHits[RightFoot],
                _weight);
            var drop = new Vector3(0f, -pose.PelvisDrop, 0f);

            for (var i = 0; i < _footCount; i++)
            {
                var placed = i == LeftFoot ? pose.Left : pose.Right;
                if (_legs[i].OnArc)
                {
                    _targets[i] = Vector3.Lerp(_animatedFeet[i], ArcAnkle(i), _weight);
                    _tilts[i] = Quaternion.identity;
                }
                else
                {
                    _targets[i] = ToUnity(placed.Position);
                    _tilts[i] = ToUnity(placed.Tilt);
                }
            }

            // 書く前に両脚を解き、例外で片脚だけ曲がったままにならないようにする。腰を下げると脚の骨は同じだけ平行に動く。
            for (var i = 0; i < _footCount; i++)
            {
                _bends[i] = false;
                var leg = _legs[i];
                var foot = _animatedFeet[i] + drop;
                if ((_targets[i] - foot).sqrMagnitude <= _untouchedDistance * _untouchedDistance)
                {
                    continue;
                }

                var upper = leg.Upper.position + drop;
                var lower = leg.Lower.position + drop;
                _solved[i] = TwoBoneIk.Solve(
                    ToNumerics(upper),
                    ToNumerics(lower),
                    ToNumerics(foot),
                    ToNumerics(Pole(upper, lower, foot)),
                    ToNumerics(_targets[i]));
                _bends[i] = true;
            }

            _pelvisDrop = pose.PelvisDrop;
            if (pose.PelvisDrop > 0f)
            {
                _pelvis.position += drop;
            }

            for (var i = 0; i < _footCount; i++)
            {
                var leg = _legs[i];
                if (_bends[i])
                {
                    leg.Upper.rotation = ToUnity(_solved[i].RootRotation) * leg.Upper.rotation;
                    leg.Lower.rotation = ToUnity(_solved[i].MidRotation) * leg.Lower.rotation;
                }

                if (_bends[i] || Math.Abs(_tilts[i].w) < _untouchedTiltW)
                {
                    leg.Foot.rotation = _tilts[i] * _animatedFootRotations[i];
                }
            }
        }

        private float UpdateSwing(int index, float floor, bool continuing)
        {
            var leg = _legs[index];
            var animated = _animatedFeet[index];
            var contact = _planner.UpdateContact(index, animated.y - floor - _spec.FootHeight);
            switch (contact)
            {
                case StairFootContact.Lifted:
                    leg.SwingStart = _clock;

                    // 有効にした最初のフレームで浮いていた足は振りの途中なので、振りの長さを測らない。
                    leg.SwingTimed = continuing;
                    leg.OnArc = Plan(index, floor);
                    break;
                case StairFootContact.Landed:
                    if (leg.SwingTimed && _clock > leg.SwingStart)
                    {
                        leg.LastSwingSeconds = _clock - leg.SwingStart;
                    }

                    var offset = animated - transform.position;
                    offset.y = 0f;
                    leg.LandingOffset = Quaternion.Inverse(transform.rotation) * offset;
                    leg.HasLandingOffset = true;
                    leg.OnArc = false;
                    break;
                case StairFootContact.Planted:
                    leg.OnArc = false;
                    break;
            }

            return leg.OnArc && _planner.TryGetPlan(index, out var plan) ? plan.AnimationSpeedScale : 1f;
        }

        // 振りの長さと着地の位置は、アニメーションがそれを決めるので、前の一歩で測った値から予測する。測る前の一歩は寄せない。
        private bool Plan(int index, float floor)
        {
            var leg = _legs[index];
            var other = _legs[_footCount - 1 - index];
            var swingSeconds = leg.LastSwingSeconds > 0f ? leg.LastSwingSeconds : other.LastSwingSeconds;
            if (!(swingSeconds > 0f) || !leg.HasLandingOffset)
            {
                return false;
            }

            var root = transform;
            var animated = _animatedFeet[index];
            var lift = new Vector3(animated.x, animated.y - _spec.FootHeight, animated.z);
            var direction = ToNumerics(_bodyVelocity);
            var predicted = StairStepPlanner.PredictLanding(
                ToNumerics(root.position),
                direction,
                swingSeconds,
                ToNumerics(root.rotation * leg.LandingOffset));
            for (var k = 0; k < _probeHeights.Length; k++)
            {
                _probeHeights[k] = GroundHeightAt(ToUnity(_planner.ProbePoint(predicted, direction, k)), floor);
            }

            var plan = _planner.PlanLanding(index, ToNumerics(lift), predicted, direction, _probeHeights);
            leg.SwingSeconds = swingSeconds;
            return plan.Adjusted || Math.Abs(plan.Landing.Y - floor) >= _stairSpec.EdgeHeight;
        }

        // 横は着く時刻にアニメーションの足へ戻し、着いた瞬間に足が横へ跳ばないようにする。踏面に届かせるのは速さの倍率で行う。
        private Vector3 ArcAnkle(int index)
        {
            var leg = _legs[index];
            var animated = _animatedFeet[index];
            if (!_planner.TryGetPlan(index, out var plan))
            {
                return animated;
            }

            var progress = Mathf.Clamp01((_clock - leg.SwingStart) / leg.SwingSeconds);
            var arc = ToUnity(plan.PositionAt(progress));
            var horizontal = Vector3.Lerp(arc, animated, progress);
            return new Vector3(horizontal.x, arc.y + _spec.FootHeight, horizontal.z);
        }

        // アニメーションの膝の向きを保つ。伸びきって向きが取れない脚はキャラの前へ膝を出す。
        private Vector3 Pole(Vector3 upper, Vector3 lower, Vector3 foot)
        {
            var reach = foot - upper;
            var along = reach.sqrMagnitude > 0f ? Vector3.Project(lower - upper, reach) : Vector3.zero;
            var bend = lower - (upper + along);
            return bend.magnitude > _minPoleOffset
                ? lower + bend.normalized
                : lower + Vector3.ProjectOnPlane(transform.forward, reach).normalized;
        }

        private FootGroundHit CastFoot(Vector3 animatedFoot, float floor)
        {
            var origin = ToUnity(_solver.RayOrigin(ToNumerics(animatedFoot), floor));
            return TryCast(origin, out var hit) ? new FootGroundHit(ToNumerics(hit.point), ToNumerics(hit.normal)) : FootGroundHit.None;
        }

        // 当たらない点を低い地面とすると穴の手前に縁ができて寄せ先を誤るので、床と同じ高さとみなす。
        private float GroundHeightAt(Vector3 point, float floor)
        {
            var origin = new Vector3(point.x, floor + _spec.RaycastUp, point.z);
            return TryCast(origin, out var hit) ? hit.point.y : floor;
        }

        private bool TryCast(Vector3 origin, out RaycastHit nearest)
        {
            nearest = default;
            var count = Physics.RaycastNonAlloc(
                origin, Vector3.down, _hits, _solver.RayLength, _settings.GroundLayers, QueryTriggerInteraction.Ignore);
            var own = _ignoredCollidersRoot != null ? _ignoredCollidersRoot : transform;
            var found = false;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.collider.transform.IsChildOf(own) || (found && hit.distance >= nearest.distance))
                {
                    continue;
                }

                nearest = hit;
                found = true;
            }

            return found;
        }

        private void TrackBody(float deltaSeconds)
        {
            var position = transform.position;
            if (!_hasLastRoot)
            {
                _bodyVelocity = Vector3.zero;
            }
            else if (deltaSeconds > 0f)
            {
                var moved = position - _lastRootPosition;
                _bodyVelocity = new Vector3(moved.x / deltaSeconds, 0f, moved.z / deltaSeconds);
            }

            _lastRootPosition = position;
            _hasLastRoot = true;
        }

        private void ClearMotion()
        {
            _planner?.Reset();
            foreach (var leg in _legs)
            {
                leg.OnArc = false;
                leg.SwingTimed = false;
            }

            _phaseSpeedScale = 1f;
            _pelvisDrop = 0f;
            _hasLastRoot = false;
            _bodyVelocity = Vector3.zero;
        }

        private void EnsureResolved()
        {
            if (_resolved)
            {
                return;
            }

            _resolved = true;
            _disabled = false;
            var problem = Resolve();
            _solver = new FootGroundSolver(_spec);
            _planner = new StairStepPlanner(_stairSpec, _footCount);
            _follower = new VisualHeightFollower(_spec);
            _probeHeights = new float[_stairSpec.ProbeCount];
            if (problem != null)
            {
                Disable(problem);
            }
        }

        private string Resolve()
        {
            _spec = FootPlacementSpec.Default;
            _stairSpec = StairStepSpec.Default;
            _pelvis = null;
            foreach (var leg in _legs)
            {
                leg.Clear();
            }

            if (_settings == null)
            {
                return "FootPlacementSettings がありません";
            }

            try
            {
                var spec = _settings.ToFootPlacementSpec();
                var stairSpec = _settings.ToStairStepSpec();
                _spec = spec;
                _stairSpec = stairSpec;
            }
            catch (InvalidOperationException e)
            {
                return e.Message;
            }

            return FindBone(_settings.PelvisPath, "腰", out _pelvis)
                ?? ResolveLeg(_legs[LeftFoot], "左", _settings.LeftUpperLegPath, _settings.LeftLowerLegPath, _settings.LeftFootPath)
                ?? ResolveLeg(_legs[RightFoot], "右", _settings.RightUpperLegPath, _settings.RightLowerLegPath, _settings.RightFootPath);
        }

        private string ResolveLeg(Leg leg, string side, string upperPath, string lowerPath, string footPath)
        {
            var problem = FindBone(upperPath, side + "脚の付け根", out var upper);
            if (problem != null)
            {
                return problem;
            }

            problem = FindBone(lowerPath, side + "脚の中間", out var lower);
            if (problem != null)
            {
                return problem;
            }

            problem = FindBone(footPath, side + "脚の先", out var foot);
            if (problem != null)
            {
                return problem;
            }

            // 腰を下げても脚が付いてこない、または付け根を回しても先が動かない並びでは、IK の目標に届かない。
            if (upper == _pelvis || !upper.IsChildOf(_pelvis))
            {
                return $"{side}脚の付け根 '{upperPath}' が腰 '{_settings.PelvisPath}' の子孫ではありません";
            }

            if (lower == upper || !lower.IsChildOf(upper))
            {
                return $"{side}脚の中間 '{lowerPath}' が付け根 '{upperPath}' の子孫ではありません";
            }

            if (foot == lower || !foot.IsChildOf(lower))
            {
                return $"{side}脚の先 '{footPath}' が中間 '{lowerPath}' の子孫ではありません";
            }

            leg.Upper = upper;
            leg.Lower = lower;
            leg.Foot = foot;
            return null;
        }

        private string FindBone(string path, string label, out Transform bone)
        {
            bone = null;
            if (string.IsNullOrEmpty(path))
            {
                return $"{label}の骨のパスが空です";
            }

            bone = transform.Find(path);
            return bone == null ? $"{label}の骨 '{path}' が '{name}' の下に見つかりません" : null;
        }

        private bool BonesAlive()
        {
            if (_pelvis == null)
            {
                return false;
            }

            foreach (var leg in _legs)
            {
                if (leg.Upper == null || leg.Lower == null || leg.Foot == null)
                {
                    return false;
                }
            }

            return true;
        }

        private void Disable(string reason)
        {
            _disabled = true;
            if (_warned)
            {
                return;
            }

            _warned = true;
            Debug.LogWarning($"{LogTag} '{name}' の足の IK を切ります: {reason}", this);
        }

        private static NVector3 ToNumerics(Vector3 value)
        {
            return new NVector3(value.x, value.y, value.z);
        }

        private static Vector3 ToUnity(NVector3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        private static Quaternion ToUnity(NQuaternion value)
        {
            return new Quaternion(value.X, value.Y, value.Z, value.W);
        }

        private sealed class Leg
        {
            public Transform Upper;
            public Transform Lower;
            public Transform Foot;
            public bool OnArc;
            public bool SwingTimed;
            public float SwingStart;
            public float SwingSeconds;
            public float LastSwingSeconds;
            public bool HasLandingOffset;
            public Vector3 LandingOffset;

            public void Clear()
            {
                Upper = null;
                Lower = null;
                Foot = null;
                OnArc = false;
                SwingTimed = false;
                SwingStart = 0f;
                SwingSeconds = 0f;
                LastSwingSeconds = 0f;
                HasLandingOffset = false;
                LandingOffset = Vector3.zero;
            }
        }
    }
}
