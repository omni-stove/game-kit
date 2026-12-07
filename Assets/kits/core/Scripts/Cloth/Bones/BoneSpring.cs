using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    [DisallowMultipleComponent]
    public sealed class BoneSpring : MonoBehaviour
    {
        [SerializeField, Tooltip("揺らす骨の根元。子孫をたどって鎖にする")]
        private Transform _root;

        [SerializeField]
        private BoneSpringSetting _setting;

        [SerializeField, Tooltip("揺らさない骨。その子孫も揺らさない")]
        private Transform[] _excludedBones = Array.Empty<Transform>();

        [SerializeField, Tooltip("ClothCollider を探すキャラクターの根。空の欄は親の Animator、無ければ一番上の親から探す")]
        private Transform _characterRoot;

        private readonly List<BoneSpringChain> _chains = new List<BoneSpringChain>();
        private readonly List<ClothCollider> _colliders = new List<ClothCollider>();
        private readonly List<ClothColliderShape> _shapes = new List<ClothColliderShape>();
        private readonly HashSet<Transform> _excluded = new HashSet<Transform>();
        private bool _resetPending = true;

        public Transform Root
        {
            get => _root;
            set
            {
                _root = value;
                Invalidate();
            }
        }

        public BoneSpringSetting Setting
        {
            get => _setting;
            set
            {
                _setting = value;
                Invalidate();
            }
        }

        public Transform CharacterRoot
        {
            get => _characterRoot;
            set
            {
                _characterRoot = value;
                if (IsInitialized)
                {
                    RefreshColliders();
                }
            }
        }

        public IReadOnlyList<Transform> ExcludedBones => _excludedBones ?? Array.Empty<Transform>();

        public bool IsInitialized { get; private set; }

        public IReadOnlyList<BoneSpringChain> Chains => _chains;

        public IReadOnlyList<ClothColliderShape> ColliderShapes => _shapes;

        public void SetExcludedBones(IEnumerable<Transform> bones)
        {
            if (bones == null)
            {
                throw new ArgumentNullException(nameof(bones));
            }

            var list = new List<Transform>();
            foreach (var bone in bones)
            {
                if (bone == null)
                {
                    throw new ArgumentException("an excluded bone is missing", nameof(bones));
                }

                list.Add(bone);
            }

            _excludedBones = list.ToArray();
            Invalidate();
        }

        public void Initialize()
        {
            if (_root == null)
            {
                throw new InvalidOperationException($"bone spring '{name}' has no root bone");
            }

            if (_setting == null)
            {
                throw new InvalidOperationException($"bone spring '{name}' has no BoneSpringSetting");
            }

            _setting.Validate();
            Invalidate();

            _excluded.Clear();
            foreach (var bone in ExcludedBones)
            {
                if (bone != null)
                {
                    _excluded.Add(bone);
                }
            }

            var spec = _setting.Spec.Clone();
            if (!_excluded.Contains(_root))
            {
                var children = Children(_root);
                foreach (var child in children)
                {
                    Gather(_root, child, children.Count == 1, spec);
                }
            }

            if (_chains.Count == 0)
            {
                Debug.LogWarning($"[BoneSpring] the root '{_root.name}' of '{name}' has no bones to swing below it", this);
            }

            RefreshColliders();
            IsInitialized = true;
            _resetPending = true;
        }

        // コライダーは初期化のときに一度だけ探すので、あとから足した ClothCollider を当てるにはこれを呼ぶ。
        public void RefreshColliders()
        {
            ClothCollider.CollectUnder(_characterRoot != null ? _characterRoot : ClothCollider.CharacterRootOf(transform), _colliders);
            _shapes.Clear();
        }

        public void ResetPose()
        {
            foreach (var chain in _chains)
            {
                chain.RestoreAnimationPose();
                chain.State.IsInitialized = false;
            }

            _resetPending = true;
        }

        public void Tick(float deltaTime)
        {
            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "must be finite and not negative");
            }

            // LateUpdate を通らずに呼ばれても、無効の間はアニメーションの姿勢に戻すだけにする。
            if (!enabled)
            {
                RestoreAnimationPose();
                _resetPending = true;
                return;
            }

            if (!IsInitialized || _setting == null || !ChainsAreIntact())
            {
                Initialize();
            }

            foreach (var chain in _chains)
            {
                chain.TakeAnimationPose();
            }

            _setting.CollectShapes(_colliders, _shapes);
            var gravity = (float3)Physics.gravity;
            foreach (var chain in _chains)
            {
                chain.ReadTargets();
                var stepped = true;
                if (_resetPending)
                {
                    chain.Solver.Reset(chain.State, chain.Targets);
                }
                else
                {
                    stepped = chain.Solver.Advance(chain.State, chain.Targets, deltaTime, gravity, _shapes) > 0;
                }

                chain.WriteRotations(stepped);
            }

            _resetPending = false;
        }

        private void OnEnable()
        {
            _resetPending = true;
        }

        private void OnDisable()
        {
            RestoreAnimationPose();
            _resetPending = true;
        }

        // Inspector で欄を替えても setter を通らないので、次のフレームに鎖と設定を読み直させる。
        private void OnValidate()
        {
            Invalidate();
        }

        private void LateUpdate()
        {
            try
            {
                Tick(Time.deltaTime);
            }
            catch (InvalidOperationException e)
            {
                // 設定の誤りは毎フレーム同じ例外になるので、一度だけ知らせて止める。
                Debug.LogError($"[BoneSpring] {e.Message}; disabling '{name}'", this);
                enabled = false;
            }
        }

        private void Invalidate()
        {
            RestoreAnimationPose();
            _chains.Clear();
            _colliders.Clear();
            _shapes.Clear();
            IsInitialized = false;
            _resetPending = true;
        }

        private void RestoreAnimationPose()
        {
            foreach (var chain in _chains)
            {
                chain.RestoreAnimationPose();
            }
        }

        private bool ChainsAreIntact()
        {
            if (_root == null)
            {
                return false;
            }

            foreach (var chain in _chains)
            {
                if (!chain.IsIntact())
                {
                    return false;
                }
            }

            return true;
        }

        private void Gather(Transform head, Transform next, bool rotatesHead, BoneSpringSpec spec)
        {
            var bones = new List<Transform> { head };
            var current = next;
            List<Transform> children;
            while (true)
            {
                bones.Add(current);
                children = Children(current);
                if (children.Count != 1)
                {
                    break;
                }

                current = children[0];
            }

            var branches = children.Count > 1;
            _chains.Add(new BoneSpringChain(bones, rotatesHead, !branches, spec));
            if (!branches)
            {
                return;
            }

            foreach (var child in children)
            {
                Gather(current, child, false, spec);
            }
        }

        private List<Transform> Children(Transform bone)
        {
            var children = new List<Transform>(bone.childCount);
            for (var i = 0; i < bone.childCount; i++)
            {
                var child = bone.GetChild(i);
                if (!_excluded.Contains(child))
                {
                    children.Add(child);
                }
            }

            return children;
        }
    }
}
