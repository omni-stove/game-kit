using System;
using UnityEditor;

namespace GameKit.Cloth.Editor
{
    public static class ClothCookMenu
    {
        public const string MenuPath = "CONTEXT/ClothSetting/Cook";

        [MenuItem(MenuPath)]
        private static void CookFromMenu(MenuCommand command)
        {
            Cook((ClothSetting)command.context);
        }

        public static void Cook(ClothSetting setting)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            Undo.RecordObject(setting, "Cook Cloth");
            ClothCooker.Cook(setting);
            EditorUtility.SetDirty(setting);
        }
    }
}
