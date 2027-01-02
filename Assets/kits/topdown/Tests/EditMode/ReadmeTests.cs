using System.IO;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Editor;
using TopDown.Runtime;

namespace TopDown.Tests
{
    public sealed class ReadmeTests
    {
        private static readonly string[] _slotsTheReadmeNames = { "_feedback", "_sounds", "_touchControls", "_soundCatalog", "_musicCatalog", "_inputActions" };

        // 前の版の Sounds の欄の名前。README の移す手順が、欄の名前から引くキーと同じ名前を書いているかを見る。
        private static readonly string[] _formerSoundSlots = { "Swing", "Dodge", "Enemy Hit", "Enemy Down", "Enemy Windup", "Player Hurt", "Room Cleared", "Won", "Lost" };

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

        [Test]
        public void TheReadmeNamesTheSoundMusicAndTouchItemsThatExist()
        {
            var readme = File.ReadAllText(PathOf("README.md"));

            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.SoundsPath + ".json`"));
            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.TouchControlsPath + ".json`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.FeedbackJson.SoundItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.SoundJson.SoundsItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.SoundJson.VolumeItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.SoundJson.MinIntervalSecondsItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.SoundJson.MaxVoicesItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.TouchControlsJson.SticksItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.TouchControlsJson.ButtonsItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.TouchControlsJson.XItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.TouchControlsJson.YItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.TouchControlsJson.RadiusItem + "`"));
            Assert.That(readme, Does.Contain("`Assets > Create > " + MenuOf(typeof(GameKit.Runtime.SoundCatalog)).Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`Assets > Create > " + MenuOf(typeof(GameKit.Runtime.MusicCatalog)).Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("`" + UnityEditor.ObjectNames.NicifyVariableName("_clips") + "`"));
            Assert.That(typeof(GameKit.Runtime.SoundCatalog).GetField("_clips", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
            foreach (var field in new[] { "_match", "_victory", "_defeat" })
            {
                Assert.That(typeof(GameKit.Runtime.MusicCatalog).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null, field);
                Assert.That(readme, Does.Contain("`" + UnityEditor.ObjectNames.NicifyVariableName(field) + "`"), field);
            }

            foreach (var key in SoundKeys.Keys)
            {
                Assert.That(readme, Does.Contain("`" + key + "`"), key);
            }

            for (var i = 0; i < _formerSoundSlots.Length; i++)
            {
                Assert.That(readme, Does.Contain("`" + _formerSoundSlots[i] + "`"), _formerSoundSlots[i]);
                var key = _formerSoundSlots[i].Replace(" ", string.Empty);
                Assert.That(char.ToLowerInvariant(key[0]) + key.Substring(1), Is.EqualTo(SoundKeys.Keys[i]), "the key is the slot name with no spaces and a small first letter");
            }
        }

        private static string MenuOf(System.Type type)
        {
            var menu = (UnityEngine.CreateAssetMenuAttribute)System.Attribute.GetCustomAttribute(type, typeof(UnityEngine.CreateAssetMenuAttribute));
            Assert.That(menu, Is.Not.Null, type.Name);
            return menu.menuName;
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
