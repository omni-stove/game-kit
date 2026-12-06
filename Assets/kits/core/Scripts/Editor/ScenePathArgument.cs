using System;

namespace GameKit.Editor
{
    public static class ScenePathArgument
    {
        // 既定の保存先を確かめないのは、サンプルの既定がサンプルを取り込んだ場所から決まり、引数があるときは求めずに済ませたいため。
        public static string Resolve(string[] args, string argument, string defaultPath)
        {
            // 値が - で始まれば断るので、- で始まらない名前は値と見分けられない。
            if (string.IsNullOrWhiteSpace(argument) || !argument.StartsWith("-", StringComparison.Ordinal))
            {
                throw new ArgumentException("the scene path argument must start with '-': '" + argument + "'", nameof(argument));
            }

            if (args == null)
            {
                return defaultPath;
            }

            string path = null;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] != argument)
                {
                    continue;
                }

                if (path != null)
                {
                    throw new ArgumentException(argument + " is given more than once", nameof(args));
                }

                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException(argument + " needs a scene path after it", nameof(args));
                }

                path = args[i + 1].Replace('\\', '/');
                i++;
            }

            if (path == null)
            {
                return defaultPath;
            }

            Validate(path);
            return path;
        }

        public static void Validate(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("the scene path must not be empty", nameof(path));
            }

            if (!path.StartsWith("Assets/", StringComparison.Ordinal)
                || !path.EndsWith(".unity", StringComparison.Ordinal)
                || path.Contains("//")
                || Array.IndexOf(path.Split('/'), "..") >= 0
                || Array.IndexOf(path.Split('/'), ".") >= 0)
            {
                throw new ArgumentException("the scene path must be a .unity file under Assets/ without '.', '..' or empty folders: '" + path + "'", nameof(path));
            }
        }
    }
}
