using System;
using UnityEditor;

namespace GameKit.Cloth.Editor
{
    public static class ClothBakeMenu
    {
        public const string MenuPath = "CONTEXT/ClothDeformer/Bake";
        public const string ProgressTitle = "Bake Cloth";

        [MenuItem(MenuPath)]
        private static void BakeFromMenu(MenuCommand command)
        {
            Bake((ClothDeformer)command.context);
        }

        [MenuItem(MenuPath, true)]
        private static bool CanBakeFromMenu(MenuCommand command)
        {
            // Prefab アセットはそのまま揺らせない（親の設定や骨の書き換えが起きる）ので、シーン上のものだけを対象にする。
            return !EditorApplication.isPlayingOrWillChangePlaymode
                && command.context != null
                && !EditorUtility.IsPersistent(command.context);
        }

        public static ClothBakedClip Bake(ClothDeformer deformer)
        {
            if (deformer == null)
            {
                throw new ArgumentNullException(nameof(deformer));
            }

            var spec = new ClothBakeSpec();
            var path = ClothBaker.DefaultPathFor(deformer);
            var frameCount = spec.FrameCount;
            try
            {
                return ClothBaker.BakeAndSave(
                    deformer,
                    spec,
                    path,
                    (frame, _) => EditorUtility.DisplayProgressBar(ProgressTitle, $"{deformer.name}: {frame + 1}/{frameCount}", (frame + 1) / (float)frameCount));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
