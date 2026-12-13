using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityMesh = UnityEngine.Mesh;

namespace GameKit.Meshes.Editor
{
    public static class MeshLodMenu
    {
        public const string MenuPath = "Assets/Game Kit/Mesh/Create LODs";

        // 一緒に MeshLodSetting を選んでいればその作り方で、無ければ既定の作り方で、選んだメッシュごとに隣へ LOD のアセットを作る。
        [MenuItem(MenuPath)]
        private static void CreateFromMenu()
        {
            CreateFor(Selection.objects);
        }

        [MenuItem(MenuPath, true)]
        private static bool CanCreateFromMenu()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode && SelectedMeshes(Selection.objects).Count > 0;
        }

        public static IReadOnlyList<MeshLodResult> CreateFor(IReadOnlyList<Object> selection)
        {
            var spec = SelectedSpec(selection);
            var results = new List<MeshLodResult>();
            foreach (var mesh in SelectedMeshes(selection))
            {
                results.Add(MeshLodAssets.BuildAndSave(mesh, spec, MeshLodAssets.DefaultOutPath(mesh)));
            }

            return results;
        }

        // Mesh アセットのほか、MeshFilter・SkinnedMeshRenderer を持つ GameObject (モデルやプレハブ、シーンのもの) からも拾う。
        public static IReadOnlyList<UnityMesh> SelectedMeshes(IReadOnlyList<Object> selection)
        {
            var meshes = new List<UnityMesh>();
            if (selection == null)
            {
                return meshes;
            }

            foreach (var item in selection)
            {
                switch (item)
                {
                    case UnityMesh mesh:
                        Add(meshes, mesh);
                        break;
                    case GameObject gameObject:
                        foreach (var filter in gameObject.GetComponentsInChildren<MeshFilter>(true))
                        {
                            Add(meshes, filter.sharedMesh);
                        }

                        foreach (var skinned in gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            Add(meshes, skinned.sharedMesh);
                        }

                        break;
                }
            }

            return meshes;
        }

        public static MeshLodSpec SelectedSpec(IReadOnlyList<Object> selection)
        {
            if (selection != null)
            {
                foreach (var item in selection)
                {
                    if (item is MeshLodSetting setting)
                    {
                        var spec = setting.Spec.Clone();
                        spec.Validate();
                        return spec;
                    }
                }
            }

            return new MeshLodSpec();
        }

        private static void Add(List<UnityMesh> meshes, UnityMesh mesh)
        {
            if (mesh && !meshes.Contains(mesh))
            {
                meshes.Add(mesh);
            }
        }
    }
}
