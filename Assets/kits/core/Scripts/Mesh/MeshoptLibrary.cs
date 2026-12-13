using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GameKit.Meshes
{
    // meshopt のライブラリを開き、開けたものはパスごとに持ち続ける。
    // 開けなかったときは持たないので、make meshopt でライブラリを置いた後は Editor を開き直さずに使える。
    public static class MeshoptLibrary
    {
        public const string InstallHint = "run make meshopt (Assets/kits/core/Tools~/meshopt.sh) to build it";

        private static readonly Dictionary<string, MeshoptNative> _loaded = new Dictionary<string, MeshoptNative>();
        private static readonly object _gate = new object();

        public static MeshoptNative Load(string libraryFolder, out string failure)
        {
            return Load(libraryFolder, MeshoptPaths.Current, Application.dataPath, Application.isEditor, out failure);
        }

        public static MeshoptNative Load(string libraryFolder, MeshoptPlatform platform, string dataPath, bool isEditor, out string failure)
        {
            if (platform == MeshoptPlatform.Unsupported)
            {
                failure = "meshopt has no library for " + Application.platform + "; LODs are left as the source mesh";
                return null;
            }

            var candidates = MeshoptPaths.LibraryCandidates(libraryFolder, platform, dataPath, isEditor);
            string path = null;
            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    path = candidate;
                    break;
                }
            }

            if (path == null)
            {
                failure = "no meshopt library at " + string.Join(" or ", candidates) + "; " + InstallHint;
                return null;
            }

            lock (_gate)
            {
                if (_loaded.TryGetValue(path, out var cached))
                {
                    failure = null;
                    return cached;
                }

                var native = MeshoptNative.Load(path, platform, out failure);
                if (native != null)
                {
                    _loaded[path] = native;
                    Debug.Log(MeshLog.LibraryLoaded(path, native.Version));
                }

                return native;
            }
        }
    }
}
