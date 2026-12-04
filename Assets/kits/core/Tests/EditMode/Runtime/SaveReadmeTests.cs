using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    // README の「セーブ」の手順が名指しするファイル・部品・欄・口が、コードに実在するかだけを見る。
    public sealed class SaveReadmeTests
    {
        [Test]
        public void TheSaveStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + BackupSaveJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("\"" + BackupSaveJson.GenerationsItem + "\""));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(SaveBundle).FullName + "`"));
            Assert.That(readme, Does.Contain("`gamekit " + typeof(AutosaveTimer).FullName + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(PersistentObject) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(PersistentObject.Id) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(PersistentObject) + "." + nameof(PersistentObject.Bind) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(PersistentObject.SetState) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(PersistentObject) + "." + nameof(PersistentObject.Restored) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(WorldStateRestorer) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(WorldStateRestorer.SceneId) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(WorldStateRestorer.Source) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(WorldStateRestorer) + "." + nameof(WorldStateRestorer.Restore) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(IWorldStateSource) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(SaveThumbnailCapture) + "." + nameof(SaveThumbnailCapture.Capture) + "`"));
            Assert.That(readme, Does.Contain("`" + PersistentObject.LogTag + "`"));
            Assert.That(readme, Does.Contain("\"" + AutosaveJson.IntervalSecondsItem + "\""));
            Assert.That(readme, Does.Contain("\"" + AutosaveJson.MinGapSecondsItem + "\""));
            Assert.That(readme, Does.Contain("\"" + AutosaveJson.BlockingReasonsItem + "\""));
        }

        private static string ReadReadme()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "core", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/core/README.md exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
