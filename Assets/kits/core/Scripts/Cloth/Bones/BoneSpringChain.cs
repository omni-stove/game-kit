using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class BoneSpringChain
    {
        private const float MinLengthSq = 1e-12f;

        private readonly Transform[] _bones;
        private readonly Vector3 _tipLocal;
        private readonly float3[] _targets;
        private readonly Quaternion[] _poseRotations;
        private readonly Quaternion[] _animated;
        private readonly Quaternion[] _written;
        private readonly bool[] _hasWritten;

        internal BoneSpringChain(IReadOnlyList<Transform> bones, bool rotatesHead, bool hasTip, BoneSpringSpec spec)
        {
            if (bones == null)
            {
                throw new ArgumentNullException(nameof(bones));
            }

            if (bones.Count < 2)
            {
                throw new ArgumentException("a chain needs a head and at least one bone after it", nameof(bones));
            }

            _bones = new Transform[bones.Count];
            for (var i = 0; i < bones.Count; i++)
            {
                _bones[i] = bones[i] != null ? bones[i] : throw new ArgumentException($"bone {i} is missing", nameof(bones));
            }

            RotatesHead = rotatesHead;
            HasTip = hasTip;
            if (hasTip)
            {
                var tip = _bones[_bones.Length - 1];
                var tipPosition = tip.position;
                _tipLocal = tip.InverseTransformPoint(tipPosition + (tipPosition - _bones[_bones.Length - 2].position));
            }

            var nodes = _bones.Length + (hasTip ? 1 : 0);
            _targets = new float3[nodes];
            _poseRotations = new Quaternion[_bones.Length];
            _animated = new Quaternion[_bones.Length];
            _written = new Quaternion[_bones.Length];
            _hasWritten = new bool[_bones.Length];
            for (var i = 0; i < _bones.Length; i++)
            {
                _animated[i] = _bones[i].localRotation;
            }

            State = new BoneSpringState(nodes);
            Solver = new BoneSpringSolver(spec);
        }

        public IReadOnlyList<Transform> Bones => _bones;

        // 枝分かれした先の鎖の頭は、親の鎖の最後の骨と同じ骨なので、二つの鎖から回さないよう頭を回さない。
        public bool RotatesHead { get; }

        // 枝分かれで終わる鎖は、最後の骨の向く先が子ごとに違って決まらないので、仮の節を伸ばさず最後の骨を回さない。
        public bool HasTip { get; }

        public BoneSpringState State { get; }

        public ReadOnlySpan<float3> Targets => _targets;

        internal BoneSpringSolver Solver { get; }

        private int FirstRotated => RotatesHead ? 0 : 1;

        private int LastRotated => HasTip ? _bones.Length - 1 : _bones.Length - 2;

        internal bool IsIntact()
        {
            for (var i = 0; i < _bones.Length; i++)
            {
                if (_bones[i] == null)
                {
                    return false;
                }
            }

            return true;
        }

        // 前のフレームに書いた回転がそのまま残っている骨は、アニメーションが書かなかった骨なので、覚えておいた姿勢へ戻してから目標を読む。
        internal void TakeAnimationPose()
        {
            for (var i = FirstRotated; i <= LastRotated; i++)
            {
                var bone = _bones[i];
                if (_hasWritten[i] && bone.localRotation == _written[i])
                {
                    bone.localRotation = _animated[i];
                }
                else
                {
                    _animated[i] = bone.localRotation;
                }

                _hasWritten[i] = false;
            }
        }

        internal void RestoreAnimationPose()
        {
            for (var i = FirstRotated; i <= LastRotated; i++)
            {
                var bone = _bones[i];
                if (_hasWritten[i] && bone != null && bone.localRotation == _written[i])
                {
                    bone.localRotation = _animated[i];
                }

                _hasWritten[i] = false;
            }
        }

        internal void ReadTargets()
        {
            for (var i = 0; i < _bones.Length; i++)
            {
                _targets[i] = _bones[i].position;
                _poseRotations[i] = _bones[i].rotation;
            }

            if (HasTip)
            {
                _targets[_targets.Length - 1] = _bones[_bones.Length - 1].TransformPoint(_tipLocal);
            }
        }

        // 親を回すと子の向きも変わるので、根元から順に、いまの向きから計算した節の向きへ回す。
        internal void WriteRotations(bool stepped = true)
        {
            var positions = State.Positions;
            if (!RotatesHead && stepped)
            {
                // 頭を回さない鎖は節 1 の骨が目標から動かないので、計算の節 1 も目標に留めて描く鎖とずれないようにする。
                // ステップを回さなかったフレームは、節 2 以降が古い位置のままなので、節 1 だけ動かすと向きがずれる。
                positions[1] = _targets[1];
                State.PreviousPositions[1] = _targets[1];
            }

            for (var i = FirstRotated; i <= LastRotated; i++)
            {
                var poseDirection = (Vector3)(_targets[i + 1] - _targets[i]);
                var simulatedDirection = (Vector3)(positions[i + 1] - positions[i]);
                if (poseDirection.sqrMagnitude <= MinLengthSq || simulatedDirection.sqrMagnitude <= MinLengthSq)
                {
                    continue;
                }

                var bone = _bones[i];
                var current = bone.rotation;
                var currentDirection = current * (Quaternion.Inverse(_poseRotations[i]) * poseDirection);
                bone.rotation = Quaternion.FromToRotation(currentDirection, simulatedDirection) * current;
                _written[i] = bone.localRotation;
                _hasWritten[i] = true;
            }
        }
    }
}
