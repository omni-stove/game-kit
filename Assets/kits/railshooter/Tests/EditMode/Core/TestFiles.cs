using System.IO;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    // キットに同梱した Resources/RailShooter の JSON を読む。
    public static class TestFiles
    {
        public static string Read(string file)
        {
            return File.ReadAllText(PathOf(file));
        }

        public static Spec ShippedSpec()
        {
            return SpecJson.Parse(Read("tuning.json"), "tuning.json");
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        public static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "railshooter", "Resources", "RailShooter", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/railshooter exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
