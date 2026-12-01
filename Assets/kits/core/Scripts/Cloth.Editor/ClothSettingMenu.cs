using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    // MenuItem の path はコンパイル時の定数でなければならないので、既定のプリセットだけを項目として並べ、アセットで足したプリセットは Other Preset... から選ぶ。
    public static class ClothSettingMenu
    {
        public const string GameObjectRoot = "GameObject/Game Kit/Cloth/";
        public const string AssetsRoot = "Assets/Game Kit/Cloth/";
        public const string RendererRoot = "CONTEXT/SkinnedMeshRenderer/Game Kit/Cloth/";
        public const string SkirtItem = "Skirt";
        public const string HairItem = "Hair";
        public const string JacketItem = "Jacket";
        public const string OtherItem = "Other Preset...";
        public const int GameObjectPriority = 49;

        [MenuItem(GameObjectRoot + SkirtItem, false, GameObjectPriority)]
        private static void SkirtFromGameObject(MenuCommand command) => FromGameObject(command, ClothPresetDefaults.SkirtId);

        [MenuItem(GameObjectRoot + HairItem, false, GameObjectPriority)]
        private static void HairFromGameObject(MenuCommand command) => FromGameObject(command, ClothPresetDefaults.HairId);

        [MenuItem(GameObjectRoot + JacketItem, false, GameObjectPriority)]
        private static void JacketFromGameObject(MenuCommand command) => FromGameObject(command, ClothPresetDefaults.JacketId);

        [MenuItem(GameObjectRoot + OtherItem, false, GameObjectPriority)]
        private static void OtherFromGameObject(MenuCommand command)
        {
            var targets = GameObjectTargets(command);
            ChoosePreset(id => Run(targets, id));
        }

        [MenuItem(GameObjectRoot + SkirtItem, true)]
        [MenuItem(GameObjectRoot + HairItem, true)]
        [MenuItem(GameObjectRoot + JacketItem, true)]
        [MenuItem(GameObjectRoot + OtherItem, true)]
        private static bool CanCreateFromGameObject(MenuCommand command) => GameObjectTargets(command).Count > 0;

        [MenuItem(AssetsRoot + SkirtItem)]
        private static void SkirtFromAssets() => FromAssets(ClothPresetDefaults.SkirtId);

        [MenuItem(AssetsRoot + HairItem)]
        private static void HairFromAssets() => FromAssets(ClothPresetDefaults.HairId);

        [MenuItem(AssetsRoot + JacketItem)]
        private static void JacketFromAssets() => FromAssets(ClothPresetDefaults.JacketId);

        [MenuItem(AssetsRoot + OtherItem)]
        private static void OtherFromAssets() => ChoosePreset(FromAssets);

        [MenuItem(AssetsRoot + SkirtItem, true)]
        [MenuItem(AssetsRoot + HairItem, true)]
        [MenuItem(AssetsRoot + JacketItem, true)]
        [MenuItem(AssetsRoot + OtherItem, true)]
        private static bool CanCreateFromAssets()
        {
            foreach (var selected in Selection.objects)
            {
                if (HasRenderers(selected))
                {
                    return true;
                }
            }

            return false;
        }

        [MenuItem(RendererRoot + SkirtItem)]
        private static void SkirtFromRenderer(MenuCommand command) => FromRenderer(command, ClothPresetDefaults.SkirtId);

        [MenuItem(RendererRoot + HairItem)]
        private static void HairFromRenderer(MenuCommand command) => FromRenderer(command, ClothPresetDefaults.HairId);

        [MenuItem(RendererRoot + JacketItem)]
        private static void JacketFromRenderer(MenuCommand command) => FromRenderer(command, ClothPresetDefaults.JacketId);

        [MenuItem(RendererRoot + OtherItem)]
        private static void OtherFromRenderer(MenuCommand command)
        {
            var renderer = command.context as SkinnedMeshRenderer;
            ChoosePreset(id => Run(renderer, id));
        }

        public static ClothSetting CreateNextTo(SkinnedMeshRenderer renderer, string presetId)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            var mesh = renderer.sharedMesh;
            if (mesh == null)
            {
                throw new ArgumentException($"the {nameof(SkinnedMeshRenderer)} on '{renderer.name}' has no mesh", nameof(renderer));
            }

            return CreateNextTo(mesh, presetId, renderer);
        }

        public static ClothSetting CreateNextTo(Mesh mesh, string presetId, UnityEngine.Object source)
        {
            var path = ClothSettingFactory.DefaultOutPath(mesh, presetId, source);
            return ClothSettingFactory.CreateAsset(mesh, presetId, path);
        }

        private static void FromGameObject(MenuCommand command, string presetId)
        {
            Run(GameObjectTargets(command), presetId);
        }

        private static void FromRenderer(MenuCommand command, string presetId)
        {
            Run(command.context as SkinnedMeshRenderer, presetId);
        }

        // 右クリックから選ぶと Unity は選んだ GameObject ごとに context を変えて呼ぶので、そのときは context の 1 つだけを扱う。
        private static List<SkinnedMeshRenderer> GameObjectTargets(MenuCommand command)
        {
            var objects = command?.context is GameObject single ? new[] { single } : Selection.gameObjects;
            var renderers = new List<SkinnedMeshRenderer>();
            foreach (var gameObject in objects)
            {
                var renderer = gameObject != null ? gameObject.GetComponent<SkinnedMeshRenderer>() : null;
                if (renderer != null)
                {
                    renderers.Add(renderer);
                }
            }

            return renderers;
        }

        private static void FromAssets(string presetId)
        {
            foreach (var selected in Selection.objects)
            {
                if (selected is Mesh mesh)
                {
                    Run(mesh, presetId, mesh);
                    continue;
                }

                if (!(selected is GameObject root))
                {
                    continue;
                }

                var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (renderers.Length == 1)
                {
                    Run(renderers[0].sharedMesh, presetId, root);
                }
                else if (renderers.Length > 1)
                {
                    ChooseRenderer(root, renderers, renderer => Run(renderer.sharedMesh, presetId, root));
                }
            }
        }

        private static bool HasRenderers(UnityEngine.Object selected)
        {
            return selected is Mesh
                || (selected is GameObject root && root.GetComponentInChildren<SkinnedMeshRenderer>(true) != null);
        }

        private static void ChoosePreset(Action<string> chosen)
        {
            var menu = new GenericMenu();
            foreach (var id in ClothPresetLibrary.Ids())
            {
                var captured = id;
                menu.AddItem(new GUIContent(captured), false, () => chosen(captured));
            }

            menu.ShowAsContext();
        }

        private static void ChooseRenderer(GameObject root, SkinnedMeshRenderer[] renderers, Action<SkinnedMeshRenderer> chosen)
        {
            var menu = new GenericMenu();
            foreach (var renderer in renderers)
            {
                var captured = renderer;
                menu.AddItem(new GUIContent(ClothSettingFactory.PathFrom(root.transform, renderer.transform)), false, () => chosen(captured));
            }

            menu.ShowAsContext();
        }

        private static void Run(IEnumerable<SkinnedMeshRenderer> renderers, string presetId)
        {
            foreach (var renderer in renderers)
            {
                Run(renderer, presetId);
            }
        }

        private static void Run(SkinnedMeshRenderer renderer, string presetId)
        {
            if (renderer == null)
            {
                return;
            }

            Report(() => CreateNextTo(renderer, presetId), renderer);
        }

        private static void Run(Mesh mesh, string presetId, UnityEngine.Object source)
        {
            if (mesh == null)
            {
                Debug.LogError($"{ClothSettingFactory.LogTag} '{source.name}' has a {nameof(SkinnedMeshRenderer)} without a mesh", source);
                return;
            }

            Report(() => CreateNextTo(mesh, presetId, source), source);
        }

        // 複数を選んで作るとき、1 つの失敗で残りを止めないよう、1 つずつ受け止めて Console に出す。
        private static void Report(Func<ClothSetting> create, UnityEngine.Object source)
        {
            try
            {
                var setting = create();
                // 選択を移すと、Unity が残りの GameObject に続けて呼ぶ間に Selection が変わってしまうので、Ping で示すだけにする。
                EditorGUIUtility.PingObject(setting);
                Debug.Log($"{ClothSettingFactory.LogTag} created '{AssetDatabase.GetAssetPath(setting)}'", setting);
            }
            catch (Exception e)
            {
                Debug.LogException(e, source);
            }
        }
    }
}
