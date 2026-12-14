using System.IO;
using System.Reflection;
using GameKit.Meshes.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Meshes.Tests
{
    // README の meshoptimizer を置く・メッシュの LOD を作る手順が名指しするコマンド・メニュー・メソッド・引数・欄・ログの行と、THIRD_PARTY_NOTICES の節が実在するかだけを見る。
    public sealed class MeshLodReadmeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string ExampleJson = "{ \"_levels\": [ { \"_ratio\": 0.5, \"_maxError\": 0.01 }, { \"_ratio\": 0.25, \"_maxError\": 0.02 } ] }";

        [Test]
        public void TheInstallStepNamesTheScriptAndItsLines()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");
            var script = ReadRepoFile("Assets", "kits", "core", "Tools~", "meshopt.sh");

            Assert.That(readme, Does.Contain("`make meshopt`"));
            Assert.That(readme, Does.Contain("Tools~/meshopt.sh"));
            Assert.That(readme, Does.Contain("`Assets/" + MeshLodSpec.DefaultLibraryFolder + "/<OS>/`"));
            Assert.That(readme, Does.Contain("`meshopt: done`"));
            Assert.That(script, Does.Contain("log \"done;"));
            Assert.That(readme, Does.Contain("`skipping the build`"));
            Assert.That(script, Does.Contain("skipping the build"));
            Assert.That(ReadRepoFile(".mise", "tasks.toml"), Does.Contain("[meshopt]"));
        }

        [Test]
        public void TheLodStepsNameWhatExists()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");

            Assert.That(readme, Does.Contain("`" + MeshLodMenu.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + MeshLodMenu.MenuPath.Substring("Assets/".Length).Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(MeshLodCommandLine).FullName + "." + nameof(MeshLodCommandLine.Run)));
            Assert.That(readme, Does.Contain(MeshLodCommandLine.TargetArgument + " "));
            Assert.That(readme, Does.Contain(MeshLodCommandLine.SpecArgument + " "));
            Assert.That(readme, Does.Contain(MeshLodCommandLine.OutArgument + " "));
            Assert.That(readme, Does.Contain("`<メッシュ名>" + MeshLodAssets.OutSuffix + MeshLodAssets.AssetExtension + "`"));
            Assert.That(readme, Does.Contain("`" + MeshLog.Tag + "`"));
        }

        [Test]
        public void TheSettingStepNamesItsMenuAndFields()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");
            var menu = typeof(MeshLodSetting).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(readme, Does.Contain("`Assets > Create > " + menu.menuName.Replace("/", " > ") + "`"));
            AssertField(readme, typeof(MeshLodSetting), "_spec");
            AssertField(readme, typeof(MeshLodSpec), "_levels");
            AssertField(readme, typeof(MeshLodLevel), "_ratio");
            AssertField(readme, typeof(MeshLodLevel), "_maxError");
        }

        [Test]
        public void TheExampleJsonIsInTheReadmeAndReads()
        {
            Assert.That(ReadRepoFile("Assets", "kits", "core", "README.md"), Does.Contain(ExampleJson));

            var spec = MeshLodSpec.FromJson(ExampleJson, "README");

            Assert.That(spec.Levels.Count, Is.EqualTo(2));
            Assert.That(spec.Levels[0].Ratio, Is.EqualTo(0.5f));
            Assert.That(spec.Levels[1].MaxError, Is.EqualTo(0.02f));
        }

        [Test]
        public void TheNoticesCarryTheMeshoptimizerLicense()
        {
            var notices = ReadRepoFile("Assets", "kits", "core", "THIRD_PARTY_NOTICES.md");

            Assert.That(notices, Does.Contain("## meshoptimizer"));
            Assert.That(notices, Does.Contain("Arseny Kapoulkine"));
            Assert.That(notices, Does.Contain("`Tools~/meshopt.sh`"));
        }

        private static void AssertField(string readme, System.Type type, string field)
        {
            Assert.That(type.GetField(field, Fields), Is.Not.Null, type.Name + "." + field);
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
        }

        private static string ReadRepoFile(params string[] parts)
        {
            var relative = Path.Combine(parts);
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, relative);
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore($"{string.Join("/", parts)} exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
