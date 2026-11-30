using System;
using Shooter.Core;
using Shooter.Editor;
using NUnit.Framework;
using UnityEditor;

namespace Shooter.Tests.EditMode
{
    public sealed class AssetRootsTests
    {
        private bool _hadPreference;
        private string _savedPreference;

        // 開発者が EditorPrefs で出力先を変えていても既定のパスを確かめられるよう、テストの間だけ外して後で戻す。
        [SetUp]
        public void SetUp()
        {
            _hadPreference = EditorPrefs.HasKey(AssetRoots.PrefsKey);
            _savedPreference = EditorPrefs.GetString(AssetRoots.PrefsKey, string.Empty);
            EditorPrefs.DeleteKey(AssetRoots.PrefsKey);
        }

        [TearDown]
        public void TearDown()
        {
            if (_hadPreference)
            {
                EditorPrefs.SetString(AssetRoots.PrefsKey, _savedPreference);
            }
            else
            {
                EditorPrefs.DeleteKey(AssetRoots.PrefsKey);
            }
        }

        // Assets/kits/shooter の直書きにしないのは、利用側のプロジェクトに testables で入れたとき (Packages/com.omnistove.game-kit.shooter から読む) も通すため。
        private static string ExpectedBundled =>
            UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(AssetRoots).Assembly) == null
                ? "Assets/kits/shooter"
                : "Packages/com.omnistove.game-kit.shooter";

        [Test]
        public void TheArgumentAndThePreferenceKeepTheirNamesFromBeforeTheRename()
        {
            Assert.That(AssetRoots.ArgumentName, Is.EqualTo("-shooterKitRoot"));
            Assert.That(AssetRoots.PrefsKeyPrefix, Is.EqualTo("Shooter.KitRoot:"));
            Assert.That(AssetRoots.LogTag, Is.EqualTo("[AssetRoots]"));
        }

        [Test]
        public void OutputAndBundledDefaultToTheKitFolders()
        {
            Assert.That(AssetRoots.Output, Is.EqualTo(AssetRoots.DefaultOutput));
            Assert.That(AssetRoots.Bundled, Is.EqualTo(ExpectedBundled));
            Assert.That(AssetRoots.BundledPath("UI/Resources"), Is.EqualTo(ExpectedBundled + "/UI/Resources"));
        }

        [Test]
        public void UseDefaultOutputChangesTheFallbackUntilCleared()
        {
            var before = AssetRoots.DefaultOutput;
            try
            {
                AssetRoots.UseDefaultOutput("Assets/MyGame/");

                Assert.That(AssetRoots.DefaultOutput, Is.EqualTo("Assets/MyGame"));
                Assert.That(AssetRoots.Output, Is.EqualTo("Assets/MyGame"));
                Assert.That(AssetRoots.ResolveOutput(null, "Assets/FromPrefs"), Is.EqualTo("Assets/FromPrefs"), "the preference still wins");
                Assert.Throws<ArgumentException>(() => AssetRoots.UseDefaultOutput("Packages/com.omnistove.game-kit.shooter"));

                AssetRoots.UseDefaultOutput(null);

                Assert.That(AssetRoots.DefaultOutput, Is.EqualTo(KitPaths.DefaultRoot));
            }
            finally
            {
                AssetRoots.UseDefaultOutput(before == KitPaths.DefaultRoot ? null : before);
            }
        }
        [Test]
        public void PhysicalPathResolvesOnlyPackagePaths()
        {
            Assert.That(AssetRoots.PhysicalPath("Assets/MyGame/Weapons/Json"), Is.EqualTo("Assets/MyGame/Weapons/Json"));
            Assert.That(AssetRoots.PhysicalPath(null), Is.Null);

            var resolved = AssetRoots.PhysicalPath("Packages\\com.omnistove.game-kit.shooter\\Weapons\\Json");
            Assert.That(System.IO.Path.IsPathRooted(resolved), Is.True, resolved);
            Assert.That(resolved, Does.Not.Contain("\\"));
            Assert.That(resolved, Does.EndWith("/Weapons/Json"));
        }

        [Test]
        public void TheBundledTuningCanBeReadFromDisk()
        {
            Assert.That(System.IO.Directory.Exists(AssetRoots.PhysicalPath(AssetRoots.BundledPath("Resources/Tuning"))), Is.True);
        }

        [Test]
        public void GeneratedAssetPathsFollowTheOutputRoot()
        {
            var root = AssetRoots.DefaultOutput;

            Assert.That(GameRulesAssets.Folder, Is.EqualTo(root + "/Rules"));
            Assert.That(WeaponAssets.Folder, Is.EqualTo(root + "/Weapons"));
            Assert.That(WeaponAssets.CatalogPath, Is.EqualTo(root + "/Weapons/WeaponCatalog.asset"));
            Assert.That(WeaponJsonImporter.DefaultOutputFolder, Is.EqualTo(root + "/Weapons"));
        }

        [Test]
        public void TheCharacterRigIsWrittenInsideTheKit()
        {
            Assert.That(CharacterRigBuilder.Folder, Is.EqualTo(ExpectedBundled + "/Characters"));
            Assert.That(CharacterRigBuilder.ControllerPath, Is.EqualTo(ExpectedBundled + "/Characters/CharacterRig.controller"));
            Assert.That(CharacterRigBuilder.ClipFolder, Is.EqualTo(ExpectedBundled + "/Characters/Clips"));
        }

        [Test]
        public void PreferenceMovesEveryGeneratedPath()
        {
            AssetRoots.SetPreferredOutput("Assets/ShooterKit/");

            Assert.That(AssetRoots.Output, Is.EqualTo("Assets/ShooterKit"));
            Assert.That(WeaponAssets.CatalogPath, Is.EqualTo("Assets/ShooterKit/Weapons/WeaponCatalog.asset"));
            Assert.That(GameRulesAssets.Folder, Is.EqualTo("Assets/ShooterKit/Rules"));
            Assert.That(AssetRoots.OutputScene("MainMenu"), Is.EqualTo("Assets/ShooterKit/Scenes/MainMenu.unity"));
            Assert.That(AssetRoots.Bundled, Is.EqualTo(ExpectedBundled), "the bundled source does not follow the output root");

            AssetRoots.ClearPreferredOutput();

            Assert.That(AssetRoots.Output, Is.EqualTo(AssetRoots.DefaultOutput));
        }

        [Test]
        public void SetPreferredOutputRejectsReadOnlyRootsWithoutSavingThem()
        {
            Assert.Throws<ArgumentException>(() => AssetRoots.SetPreferredOutput("Packages/com.omnistove.game-kit.shooter"));
            Assert.That(EditorPrefs.HasKey(AssetRoots.PrefsKey), Is.False);
        }

        [Test]
        public void ResolveOutputPrefersTheArgumentOverThePreference()
        {
            var args = new[] { "Unity", "-batchmode", AssetRoots.ArgumentName, "Assets/FromArgs", "-quit" };

            Assert.That(AssetRoots.ResolveOutput(args, "Assets/FromPrefs"), Is.EqualTo("Assets/FromArgs"));
            Assert.That(AssetRoots.ResolveOutput(new[] { "Unity", "-batchmode" }, "Assets/FromPrefs"), Is.EqualTo("Assets/FromPrefs"));
            Assert.That(AssetRoots.ResolveOutput(new[] { "Unity" }, string.Empty), Is.EqualTo(AssetRoots.DefaultOutput));
            Assert.That(AssetRoots.ResolveOutput(null, null), Is.EqualTo(AssetRoots.DefaultOutput));
        }

        [Test]
        public void ResolveOutputNormalizesTheRoot()
        {
            var args = new[] { AssetRoots.ArgumentName, "Assets\\Kit\\" };

            Assert.That(AssetRoots.ResolveOutput(args, null), Is.EqualTo("Assets/Kit"));
        }

        [Test]
        public void ResolveOutputRejectsAMissingOrRepeatedArgument()
        {
            Assert.Throws<ArgumentException>(() => AssetRoots.ResolveOutput(new[] { AssetRoots.ArgumentName }, null));
            Assert.Throws<ArgumentException>(() => AssetRoots.ResolveOutput(new[] { AssetRoots.ArgumentName, "-quit" }, null));
            Assert.Throws<ArgumentException>(
                () => AssetRoots.ResolveOutput(new[] { AssetRoots.ArgumentName, "Assets/A", AssetRoots.ArgumentName, "Assets/B" }, null));
        }

        [TestCase("Packages/com.omnistove.game-kit.shooter")]
        [TestCase("Assets")]
        [TestCase("ProjectSettings")]
        [TestCase("Assets/../Packages")]
        public void ResolveOutputRejectsRootsOutsideAssets(string root)
        {
            Assert.Throws<ArgumentException>(() => AssetRoots.ResolveOutput(new[] { AssetRoots.ArgumentName, root }, null));
            Assert.Throws<ArgumentException>(() => AssetRoots.ResolveOutput(null, root));
        }

        [Test]
        public void ResolveBundledUsesThePackageWhenThereIsOne()
        {
            Assert.That(AssetRoots.ResolveBundled("Packages/com.omnistove.game-kit.shooter"), Is.EqualTo("Packages/com.omnistove.game-kit.shooter"));
            Assert.That(AssetRoots.ResolveBundled(null), Is.EqualTo(KitPaths.DefaultRoot));
            Assert.That(AssetRoots.ResolveBundled(string.Empty), Is.EqualTo(KitPaths.DefaultRoot));
        }
    }
}
