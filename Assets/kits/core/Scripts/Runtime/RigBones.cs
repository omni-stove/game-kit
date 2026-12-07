using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // IK のリグ (FootPlacementRig・ChainIkRig) が設定のパスから骨を引き、引いた骨が残っているかを見る。
    // 見つからないときに例外でなく理由の文を返すのは、リグが IK を切って一度だけ知らせ、ゲームを止めないため。
    public static class RigBones
    {
        public static string Find(Transform root, string path, string label, out Transform bone)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            bone = null;
            if (string.IsNullOrEmpty(path))
            {
                return $"{label}の骨のパスが空です";
            }

            bone = root.Find(path);
            return bone == null ? $"{label}の骨 '{path}' が '{root.name}' の下に見つかりません" : null;
        }

        // 破棄された骨も無いとみなすため、Unity の == null で比べる。
        public static bool AllAlive(IReadOnlyList<Transform> bones)
        {
            if (bones == null)
            {
                throw new ArgumentNullException(nameof(bones));
            }

            for (var i = 0; i < bones.Count; i++)
            {
                if (bones[i] == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
