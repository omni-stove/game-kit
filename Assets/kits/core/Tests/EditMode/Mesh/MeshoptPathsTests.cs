using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Meshes.Tests
{
    public sealed class MeshoptPathsTests
    {
        [TestCase(RuntimePlatform.WindowsEditor, MeshoptPlatform.Windows)]
        [TestCase(RuntimePlatform.WindowsPlayer, MeshoptPlatform.Windows)]
        [TestCase(RuntimePlatform.OSXEditor, MeshoptPlatform.MacOS)]
        [TestCase(RuntimePlatform.OSXPlayer, MeshoptPlatform.MacOS)]
        [TestCase(RuntimePlatform.LinuxEditor, MeshoptPlatform.Linux)]
        [TestCase(RuntimePlatform.LinuxServer, MeshoptPlatform.Linux)]
        [TestCase(RuntimePlatform.Android, MeshoptPlatform.Unsupported)]
        [TestCase(RuntimePlatform.IPhonePlayer, MeshoptPlatform.Unsupported)]
        public void PlatformsMapToTheFoldersMeshoptShBuildsFor(RuntimePlatform platform, MeshoptPlatform expected)
        {
            Assert.AreEqual(expected, MeshoptPaths.Of(platform));
        }

        // meshopt.sh の os と lib の組と合わせる
        [TestCase(MeshoptPlatform.Windows, "Windows", "gamekit_meshopt.dll")]
        [TestCase(MeshoptPlatform.MacOS, "macOS", "libgamekit_meshopt.dylib")]
        [TestCase(MeshoptPlatform.Linux, "Linux", "libgamekit_meshopt.so")]
        public void FolderAndFileMatchTheBuildScript(MeshoptPlatform platform, string folder, string file)
        {
            Assert.AreEqual(folder, MeshoptPaths.FolderName(platform));
            Assert.AreEqual(file, MeshoptPaths.LibraryFileName(platform));
        }

        [Test]
        public void UnsupportedHasNoFolderOrFile()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MeshoptPaths.FolderName(MeshoptPlatform.Unsupported));
            Assert.Throws<ArgumentOutOfRangeException>(() => MeshoptPaths.LibraryFileName(MeshoptPlatform.Unsupported));
        }

        [Test]
        public void TheEditorLooksOnlyUnderTheLibraryFolder()
        {
            var dataPath = Path.Combine(Path.GetTempPath(), "Game", "Assets");

            var candidates = MeshoptPaths.LibraryCandidates(MeshLodSpec.DefaultLibraryFolder, MeshoptPlatform.Linux, dataPath, true);

            CollectionAssert.AreEqual(
                new[] { Path.GetFullPath(Path.Combine(dataPath, "Plugins", "Meshopt", "Linux", "libgamekit_meshopt.so")) },
                candidates);
        }

        [Test]
        public void APlayerAlsoLooksWhereUnityGathersPlugins()
        {
            var dataPath = Path.Combine(Path.GetTempPath(), "Game_Data");

            var linux = MeshoptPaths.LibraryCandidates(MeshLodSpec.DefaultLibraryFolder, MeshoptPlatform.Linux, dataPath, false);
            var mac = MeshoptPaths.LibraryCandidates(MeshLodSpec.DefaultLibraryFolder, MeshoptPlatform.MacOS, dataPath, false);

            CollectionAssert.AreEqual(
                new[]
                {
                    Path.GetFullPath(Path.Combine(dataPath, "Plugins", "Meshopt", "Linux", "libgamekit_meshopt.so")),
                    Path.GetFullPath(Path.Combine(dataPath, "Plugins", "x86_64", "libgamekit_meshopt.so")),
                    Path.GetFullPath(Path.Combine(dataPath, "Plugins", "libgamekit_meshopt.so")),
                },
                linux);
            CollectionAssert.AreEqual(
                new[]
                {
                    Path.GetFullPath(Path.Combine(dataPath, "Plugins", "Meshopt", "macOS", "libgamekit_meshopt.dylib")),
                    Path.GetFullPath(Path.Combine(dataPath, "PlugIns", "libgamekit_meshopt.dylib")),
                },
                mac);
        }

        [Test]
        public void ARootedLibraryFolderIsUsedAsItIs()
        {
            var folder = Path.Combine(Path.GetTempPath(), "native");

            var candidates = MeshoptPaths.LibraryCandidates(folder, MeshoptPlatform.Windows, "Assets", true);

            Assert.AreEqual(Path.GetFullPath(Path.Combine(folder, "Windows", "gamekit_meshopt.dll")), candidates[0]);
        }

        [Test]
        public void AMissingLibraryNamesEveryPlaceAndTheWayToBuildIt()
        {
            var dataPath = Path.Combine(Path.GetTempPath(), "gamekit-meshopt-" + Path.GetRandomFileName());

            var native = MeshoptLibrary.Load(MeshLodSpec.DefaultLibraryFolder, MeshoptPlatform.Linux, dataPath, false, out var failure);

            Assert.IsNull(native);
            StringAssert.StartsWith("no meshopt library at " + Path.GetFullPath(Path.Combine(dataPath, "Plugins", "Meshopt", "Linux", "libgamekit_meshopt.so")) + " or ", failure);
            StringAssert.EndsWith("; " + MeshoptLibrary.InstallHint, failure);
        }

        [Test]
        public void AnUnsupportedPlatformHasNoLibrary()
        {
            var native = MeshoptLibrary.Load(MeshLodSpec.DefaultLibraryFolder, MeshoptPlatform.Unsupported, "Assets", true, out var failure);

            Assert.IsNull(native);
            StringAssert.StartsWith("meshopt has no library for ", failure);
        }

        [Test]
        public void AFileThatIsNotALibraryFailsToLoad()
        {
            var path = Path.Combine(Path.GetTempPath(), "gamekit-meshopt-" + Path.GetRandomFileName() + ".so");
            File.WriteAllText(path, "not a library");
            try
            {
                var native = MeshoptNative.Load(path, MeshoptPaths.Current, out var failure);

                Assert.IsNull(native);
                StringAssert.StartsWith("could not load " + path, failure);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
