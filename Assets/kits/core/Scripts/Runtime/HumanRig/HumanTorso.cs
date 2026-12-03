using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    public static class HumanTorso
    {
        private static readonly HumanBodyBones[] _bones = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest };

        public static List<Transform> AboveLegs(Animator animator)
        {
            var found = new List<Transform>();
            if (animator == null || !animator.isHuman)
            {
                return found;
            }

            var leg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            foreach (var id in _bones)
            {
                // Biped 由来のリグは、腿が骨盤でなく背骨の下に付く。
                var bone = animator.GetBoneTransform(id);
                if (bone != null && (leg == null || !leg.IsChildOf(bone)))
                {
                    found.Add(bone);
                }
            }

            return found;
        }
    }
}
