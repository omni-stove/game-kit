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
        private static bool CanBakeFromMenu()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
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
