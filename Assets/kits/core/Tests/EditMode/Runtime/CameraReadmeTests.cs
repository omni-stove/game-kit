using System.IO;
using System.Reflection;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    // README のカメラの追従と画面効果の手順が名指しするファイル・項目・口が、コードに実在するかだけを見る。
    public sealed class CameraReadmeTests
    {
        [Test]
        public void TheCameraAndScreenEffectStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + CameraFollowJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("`Resources/" + CameraFeelJson.ResourcePath + ".json`"));
            Assert.That(readme, Does.Contain("`Resources/" + ScreenEffectJson.ResourcePath + ".json`"));
            foreach (var item in CameraFollowJson.ItemNames)
            {
                Assert.That(readme, Does.Contain("`" + item + "`"), item);
            }

            foreach (var item in new[]
            {
                CameraFeelJson.FovMinSpeedItem,
                CameraFeelJson.FovMaxSpeedItem,
                CameraFeelJson.MaxFovBoostItem,
                CameraFeelJson.MaxRollItem,
                CameraFeelJson.MaxPunchItem,
                CameraFeelJson.PunchFrequencyItem,
                CameraFeelJson.PunchDampingItem,
                CameraFeelJson.BobVerticalItem,
                CameraFeelJson.BobLateralItem,
            })
            {
                Assert.That(readme, Does.Contain("`" + item + "`"), item);
            }

            Assert.That(readme, Does.Contain("`" + ScreenEffectJson.PulsesItem + "`"));
            Assert.That(readme, Does.Contain("`" + ScreenEffectJson.FlashDecayItem + "`"));
            Assert.That(readme, Does.Contain("`" + ScreenEffectJson.RadialBlurItem + "`"));
            Assert.That(readme, Does.Contain("\"" + ScreenEffectJson.ChromaticAberrationItem + "\""));
            Assert.That(readme, Does.Contain("\"" + ScreenEffectJson.FlashItem + "\""));

            Assert.That(readme, Does.Contain("`" + nameof(CameraRig) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(CameraRig.Offset) + "`"));
            Assert.That(readme, Does.Contain("`Follow Tuning`"));
            Assert.That(readme, Does.Contain("`Feel Tuning`"));
            Assert.That(typeof(CameraRig).GetField("_followTuning", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(typeof(CameraRig).GetField("_feelTuning", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(readme, Does.Contain("`CameraRig." + nameof(CameraRig.Follow) + "`"));
            Assert.That(readme, Does.Contain("`CameraRig." + nameof(CameraRig.Punch) + "`"));
            Assert.That(readme, Does.Contain("`CameraRig." + nameof(CameraRig.Suspend) + "(true)`"));
            Assert.That(readme, Does.Contain("`" + nameof(CameraRig.Snap) + "`"));
            Assert.That(readme, Does.Contain("`CameraRig." + nameof(CameraRig.Accessibility) + "`"));

            Assert.That(readme, Does.Contain("`" + nameof(ScreenEffects) + "`"));
            Assert.That(readme, Does.Contain("`ScreenEffects." + nameof(ScreenEffects.Pulse) + "(\"" + ScreenEffectSpec.HitId + "\")`"));
            Assert.That(readme, Does.Contain("`ScreenEffects." + nameof(ScreenEffects.SetLevel) + "`"));
            Assert.That(readme, Does.Contain("`ScreenEffects." + nameof(ScreenEffects.PulseCommand) + "`"));
            Assert.That(readme, Does.Contain("`CommandConsoleHost." + nameof(CommandConsoleHost.Register) + "(\"pulse\", effects." + nameof(ScreenEffects.PulseCommand) + ")`"));
            Assert.That(readme, Does.Contain("`Menu Pulse Id`"));
            Assert.That(typeof(ScreenEffects).GetField("_menuPulseId", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null);
            Assert.That(readme, Does.Contain("`Pulse`"));
            Assert.That(typeof(ScreenEffects).GetMethod("PulseFromMenu", BindingFlags.Instance | BindingFlags.NonPublic).GetCustomAttribute<UnityEngine.ContextMenu>().menuItem, Is.EqualTo("Pulse"));
            Assert.That(readme, Does.Contain("`ScreenEffects." + nameof(ScreenEffects.Sink) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(IScreenEffectSink) + "`"));
            Assert.That(readme, Does.Contain("`" + ScreenEffects.LogTag + "`"));
            Assert.That(readme, Does.Contain("`ScreenEffects." + nameof(ScreenEffects.Accessibility) + "`"));
            Assert.That(readme, Does.Contain("`ScreenEffects." + nameof(ScreenEffects.FlashScale) + "`"));
            Assert.That(readme, Does.Contain("`GameKit.Runtime.Universal`"));
            Assert.That(readme, Does.Contain("`RadialBlurFeature`"));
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
