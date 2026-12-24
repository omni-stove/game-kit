using System.IO;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Editor;
using TopDown.Runtime;

namespace TopDown.Tests
{
    public sealed class ReadmeTests
    {
        private static readonly string[] _slotsTheReadmeNames = { "_feedback", "_inputActions" };

        [Test]
        public void TheReadmeInstallsTheCoreFirstAtTheVersionTheKitNeeds()
        {
            var readme = File.ReadAllText(PathOf("README.md"));
            var package = File.ReadAllText(PathOf("package.json"));

            Assert.That(package, Does.Contain("\"version\": \"0.1.0\""));
            Assert.That(package, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            var core = readme.IndexOf("path=/Assets/kits/core#v0.2.0", System.StringComparison.Ordinal);
            var kit = readme.IndexOf("path=/Assets/kits/topdown#v0.1.0", System.StringComparison.Ordinal);
            Assert.That(core, Is.GreaterThanOrEqualTo(0));
            Assert.That(kit, Is.GreaterThan(core), "the core is added before the kit");
        }

        [Test]
        public void TheReadmeNamesTheSceneBuilderThatExists()
        {
            var readme = File.ReadAllText(PathOf("README.md"));

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.DefaultScenePath + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build) + " "));
            Assert.That(readme, Does.Contain(SceneBuilder.ScenePathArgument + " " + SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void TheReadmeNamesTheFlipbookAndBarItemsThatExist()
        {
            var readme = File.ReadAllText(PathOf("README.md"));

            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.TuningPath + ".json`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Runtime.SpriteFlipbook) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Runtime.SpriteFlipbook.Frames) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap.Look) + "` > `" + nameof(Look.Player) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Look.Enemy) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Look.Enemies) + "`"));
            Assert.That(readme, Does.Contain("`" + SpecJson.FlipbookStatesItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FlipbookStateMapJson.StateKeyItem + "`"));
            Assert.That(readme, Does.Contain("`" + Poses.StateKey(Pose.Walk, Heading.Left) + "`"));
            Assert.That(readme, Does.Contain("`" + SpecJson.HurtPoseSecondsItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.HealthBarJson.Item + "` > `" + GameKit.Core.HealthBarJson.FacingItem + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Core.CameraFacing.YAxis) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Core.CameraFacing.MatchCamera) + "`"));
            foreach (Pose pose in System.Enum.GetValues(typeof(Pose)))
            {
                Assert.That(readme, Does.Contain("`" + Poses.Key(pose) + "`"), pose.ToString());
            }

            foreach (Heading heading in System.Enum.GetValues(typeof(Heading)))
            {
                Assert.That(readme, Does.Contain("`" + Poses.Key(heading) + "`"), heading.ToString());
            }
        }

        [Test]
        public void TheReadmeNamesTheFeedbackAndPauseItemsThatExist()
        {
            var readme = File.ReadAllText(PathOf("README.md"));

            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.FeedbackPath + ".json`"));
            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.InputActionsPath + ".json`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FeedbackJson.FeedbacksItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FeedbackJson.HitStopItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FeedbackJson.RumbleItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FeedbackJson.LowItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FeedbackJson.HighItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FeedbackJson.SecondsItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.HitStopSpec.LightId + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.HitStopSpec.MediumId + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.HitStopSpec.HeavyId + "`"));
            Assert.That(readme, Does.Contain("`" + Controls.PauseAction + "`"));
            foreach (var field in _slotsTheReadmeNames)
            {
                Assert.That(typeof(Bootstrap).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "` の `" + UnityEditor.ObjectNames.NicifyVariableName(field) + "`"), field);
            }
        }

        // Unity はプロジェクトのルートで走らせるが、パッケージとして入れたプロジェクトには Assets/kits/topdown が無いので、見つからなければ飛ばす。
        private static string PathOf(string file)
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "topdown", file);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            Assert.Ignore("Assets/kits/topdown exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
