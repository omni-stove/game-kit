using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    internal sealed class ClothBakeMotion
    {
        private readonly Animator _animator;
        private readonly Animation _animation;
        private readonly AnimationClip _clip;
        private readonly List<Pose> _poses = new List<Pose>();

        private ClothBakeMotion(Animator animator, Animation animation, AnimationClip clip)
        {
            _animator = animator;
            _animation = animation;
            _clip = clip;
            var root = animator != null ? animator.transform : animation.transform;
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                _poses.Add(new Pose(transform));
            }
        }

        public string Source => _animator != null ? _animator.name : _animation.name;

        public static ClothBakeMotion Find(Component cloth)
        {
            var animator = cloth.GetComponentInParent<Animator>(true);
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                return new ClothBakeMotion(animator, null, null);
            }

            var animation = cloth.GetComponentInParent<Animation>(true);
            if (animation != null && animation.enabled && animation.clip != null)
            {
                return new ClothBakeMotion(null, animation, animation.clip);
            }

            return null;
        }

        public void Begin()
        {
            if (_animator != null)
            {
                _animator.Rebind();
                _animator.Update(0f);
            }
            else
            {
                _clip.SampleAnimation(_animation.gameObject, 0f);
            }
        }

        // Animator は状態遷移を前のフレームから続けて進めるので差分で渡し、clip は丸めが積もらないよう時刻を直に渡す。
        public void MoveTo(float time, float deltaTime)
        {
            if (_animator != null)
            {
                _animator.Update(deltaTime);
            }
            else
            {
                _clip.SampleAnimation(_animation.gameObject, time);
            }
        }

        public void Restore()
        {
            foreach (var pose in _poses)
            {
                pose.Apply();
            }
        }

        private readonly struct Pose
        {
            private readonly Transform _transform;
            private readonly Vector3 _position;
            private readonly Quaternion _rotation;
            private readonly Vector3 _scale;

            public Pose(Transform transform)
            {
                _transform = transform;
                _position = transform.localPosition;
                _rotation = transform.localRotation;
                _scale = transform.localScale;
            }

            public void Apply()
            {
                if (_transform == null)
                {
                    return;
                }

                _transform.localPosition = _position;
                _transform.localRotation = _rotation;
                _transform.localScale = _scale;
            }
        }
    }
}
