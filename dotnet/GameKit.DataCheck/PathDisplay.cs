using System;
using System.IO;

namespace GameKit.DataCheck
{
    public static class PathDisplay
    {
        // root の下のパスは root からの / 区切りの相対パスにし、外のパスはそのまま返す。root が null でもそのまま返す。
        public static string Of(string root, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("the path must not be empty", nameof(path));
            }

            if (string.IsNullOrEmpty(root))
            {
                return path;
            }

            var relative = Path.GetRelativePath(root, path);
            if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal))
            {
                return path;
            }

            return relative.Replace('\\', '/');
        }
    }
}
