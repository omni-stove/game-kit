using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public static class ClothPreviewTarget
    {
        // モデルを選んでいないときも開いたシーンから塗れるよう、同じメッシュを描いている Renderer を探す。
        public static SkinnedMeshRenderer FindRenderer(GameObject model, Mesh mesh)
        {
            if (mesh == null)
            {
                return null;
            }

            var renderers = model != null
                ? model.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                : Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude);
            foreach (var renderer in renderers)
            {
                if (renderer != null && renderer.sharedMesh == mesh)
                {
                    return renderer;
                }
            }

            return null;
        }

        public static Animator FindAnimator(GameObject model, SkinnedMeshRenderer renderer)
        {
            if (model != null)
            {
                var inModel = model.GetComponentInChildren<Animator>(true);
                if (inModel != null)
                {
                    return inModel;
                }
            }

            return renderer != null ? renderer.GetComponentInParent<Animator>(true) : null;
        }

        public static AnimationClip DefaultClip(Animator animator)
        {
            var controller = animator != null ? animator.runtimeAnimatorController : null;
            if (controller == null)
            {
                return null;
            }

            foreach (var clip in controller.animationClips)
            {
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }
    }
}
