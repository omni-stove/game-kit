using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using NQuaternion = System.Numerics.Quaternion;
using NVector3 = System.Numerics.Vector3;

namespace GameKit.Runtime
{
    // Animator が骨を書いたあとに当てる必要があり、LateUpdate どうしの順は Script Execution Order 次第で崩れるので、
    // 自分では更新せず、使う側が Animator の評価の後に Apply を、次の評価より前に Restore を呼ぶ。
    [DisallowMultipleComponent]
    public sealed class ChainIkRig : MonoBehaviour
    {
        public const string LogTag = "[ChainIk]";

        // ChainIk は 2 本の骨 (3 つの関節) から解く。
        private const int _minJointCount = 3;

        // これより目標が先端からずれなければ、IK の丸めで骨がアニメーションから揺れないよう書かない。
        private const float _untouchedDistance = 1e-5f;

        [SerializeField, Tooltip("鎖の IK の調整値と、根と先端の骨のパス")]
        private ChainIkSettings _settings;

        private readonly List<Transform> _bones = new List<Transform>();
        private readonly List<NVector3> _joints = new List<NVector3>();
        private readonly BoneTurns _turns = new BoneTurns();

        private bool _resolved;
        private bool _disabled;
        private bool _warned;
        private ChainIkSpec _spec = ChainIkSpec.Default;
        private float _weight;
        private bool _reached;

        public ChainIkSettings Settings => _settings;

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

        // 最後の Apply で、先端が許容誤差の内まで目標に届いたか。骨を書かなかったフレームは目標に着いているとみなす。
        public bool Reached => _reached;

        public void Configure(ChainIkSettings settings)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _resolved = false;
            _warned = false;
            _weight = 0f;
            _reached = false;
        }

        public void Apply(Transform target, Transform pole, float weight, float deltaSeconds)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            Apply(target.position, pole != null ? pole.position : (Vector3?)null, weight, deltaSeconds);
        }

        public void Apply(Vector3 target, Vector3? pole, float weight, float deltaSeconds)
        {
            RequireFinite(target, nameof(target));
            if (pole.HasValue)
            {
                RequireFinite(pole.Value, nameof(pole));
            }

            SpecGuard.Fraction(weight, nameof(weight));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            EnsureResolved();
            _reached = false;
            if (!_disabled && !BonesAlive())
            {
                Disable("骨が破棄されました");
            }

            if (_disabled)
            {
                _weight = 0f;
                return;
            }

            _weight = _spec.StepWeight(_weight, weight, deltaSeconds);
            if (!(_weight > 0f))
            {
                return;
            }

            var tip = _bones[_bones.Count - 1].position;
            if ((target - tip).sqrMagnitude <= _untouchedDistance * _untouchedDistance)
            {
                _reached = true;
                return;
            }

            ChainIkResult result;
            try
            {
                _joints.Clear();
                foreach (var bone in _bones)
                {
                    _joints.Add(ToNumerics(bone.position));
                }

                result = ChainIk.Solve(_joints, ToNumerics(target), pole.HasValue ? ToNumerics(pole.Value) : (NVector3?)null, _spec);
            }
            catch (ArgumentException e)
            {
                // 骨の長さが 0 などリグが IK に向かないときは、毎フレーム例外を出すより切って一度だけ知らせる。
                Disable(e.Message);
                _weight = 0f;
                return;
            }

            // 付け根から順に回す。Rotations[i] は親の骨を回したあとの向きに掛ける差分なので、この順でないと先端がずれる。
            for (var i = 0; i < result.Rotations.Count; i++)
            {
                var turn = ToUnity(result.Rotations[i]);
                // 目標を先端から寄せるのでなく回転を恒等から寄せるので、pole で曲げた向きも重みに合わせて戻る。
                if (_weight < 1f)
                {
                    turn = Quaternion.Slerp(Quaternion.identity, turn, _weight);
                }

                _turns.Turn(_bones[i], turn);
            }

            _reached = result.Reached && _weight >= 1f;
        }

        public void Restore()
        {
            _turns.Restore();
        }

        private void OnValidate()
        {
            _resolved = false;
            _warned = false;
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
            if (problem != null)
            {
                Disable(problem);
            }
        }

        private string Resolve()
        {
            _spec = ChainIkSpec.Default;
            _bones.Clear();
            if (_settings == null)
            {
                return "ChainIkSettings がありません";
            }

            try
            {
                _spec = _settings.ToChainIkSpec();
            }
            catch (InvalidOperationException e)
            {
                return e.Message;
            }

            var problem = FindBone(_settings.RootPath, "根", out var root);
            if (problem != null)
            {
                return problem;
            }

            problem = FindBone(_settings.TipPath, "先端", out var tip);
            if (problem != null)
            {
                return problem;
            }

            if (tip == root || !tip.IsChildOf(root))
            {
                return $"先端 '{_settings.TipPath}' が根 '{_settings.RootPath}' の子孫ではありません";
            }

            // 親をたどって集めるので、根と先端の間の Transform はすべて関節として回る。
            for (var bone = tip; bone != root; bone = bone.parent)
            {
                _bones.Add(bone);
            }

            _bones.Add(root);
            _bones.Reverse();
            if (_bones.Count < _minJointCount)
            {
                var count = _bones.Count;
                _bones.Clear();
                return $"根 '{_settings.RootPath}' から先端 '{_settings.TipPath}' までの関節が {count} つで、{_minJointCount} つに足りません";
            }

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
            foreach (var bone in _bones)
            {
                if (bone == null)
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
            Debug.LogWarning($"{LogTag} '{name}' の鎖の IK を切ります: {reason}", this);
        }

        private static void RequireFinite(Vector3 value, string paramName)
        {
            if (float.IsNaN(value.x) || float.IsInfinity(value.x)
                || float.IsNaN(value.y) || float.IsInfinity(value.y)
                || float.IsNaN(value.z) || float.IsInfinity(value.z))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }
        }

        private static NVector3 ToNumerics(Vector3 value)
        {
            return new NVector3(value.x, value.y, value.z);
        }

        private static Quaternion ToUnity(NQuaternion value)
        {
            return new Quaternion(value.X, value.Y, value.Z, value.W);
        }
    }
}
