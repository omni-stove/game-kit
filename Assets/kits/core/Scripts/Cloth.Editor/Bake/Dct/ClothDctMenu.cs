using System;
using UnityEditor;

namespace GameKit.Cloth.Editor
{
    public static class ClothDctMenu
    {
        public const string MenuPath = "CONTEXT/ClothBakedClip/Compress";

        [MenuItem(MenuPath)]
        private static void CompressFromMenu(MenuCommand command)
        {
            Compress((ClothBakedClip)command.context);
        }

        public static ClothDctCompression Compress(ClothBakedClip source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return ClothDctCompressor.CompressAsset(source, ClothDctCompressor.DefaultOutPath(source), null);
        }
    }
}
