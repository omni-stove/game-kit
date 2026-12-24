using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // 配る feedback.json が誤り無く読め、ブートストラップが鳴らす出来事のキーをすべて持つかを確かめる。読めないと何も出さない組で続き、
    // 欠けたキーは警告だけで何も出さないので、どちらも遊んでいて気付きにくいため。
    public sealed class ShippedFeedbackTests
    {
        private const string _kitFile = "Resources/Action3D/feedback.json";
        private const string _demoFile = "Samples~/Demo/Resources/Action3DDemo/feedback.json";

        // Action3D.Runtime.FeedbackKeys.All の写し。Core のテストは Runtime を参照できないので、ここに書く。
        private static readonly string[] _keys =
        {
            "enemyStomped", "poundLanded", "playerHurt", "fell", "starTaken", "coinTaken", "lifeLost", "won", "lost",
        };

        private static readonly string[] _strengths = { HitStopSpec.LightId, HitStopSpec.MediumId, HitStopSpec.HeavyId };

        private static readonly string[] _kitHitStops = { "enemyStomped", "playerHurt" };

        [TestCase(_kitFile)]
        [TestCase(_demoFile)]
        public void TheShippedFeedbackReadsAndHasEveryKey(string file)
        {
            var spec = FeedbackJson.Parse(File.ReadAllText(PathOf(file)), file);

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(_keys));
            foreach (var entry in spec.Feedbacks.Where(f => f.HasHitStop))
            {
                Assert.That(_strengths, Has.Member(entry.HitStop), entry.Key + " names a built-in hit stop strength");
            }
        }

        // 既定は控えめにするので、ヒットストップは敵を踏んだときと被弾だけに、いちばん弱い強さで掛ける。
        [Test]
        public void TheKitFeedbackStopsTimeOnlyLightlyOnStompsAndHits()
        {
            var spec = FeedbackJson.Parse(File.ReadAllText(PathOf(_kitFile)), _kitFile);

            Assert.That(spec.Feedbacks.Where(f => f.HasHitStop).Select(f => f.Key), Is.EquivalentTo(_kitHitStops));
            Assert.That(spec.Feedbacks.Where(f => f.HasHitStop).Select(f => f.HitStop), Has.All.EqualTo(HitStopSpec.LightId));
            Assert.That(spec.Feedbacks.Where(f => f.HasScreenEffect), Is.Empty, "the kit puts no ScreenEffects in the scene");
            Assert.That(spec.Find("enemyStomped").Rumble, Is.EqualTo(new RumblePulse(0.15f, 0.25f, 0.08f)));
            Assert.That(spec.Find("coinTaken").HasRumble, Is.False);
            foreach (var entry in spec.Feedbacks.Where(f => f.HasRumble))
            {
                Assert.That(entry.Rumble.Value.Low, Is.LessThanOrEqualTo(0.5f), entry.Key);
                Assert.That(entry.Rumble.Value.High, Is.LessThanOrEqualTo(0.5f), entry.Key);
            }
        }

        [Test]
        public void TheDemoFeedbackIsNotTheKits()
        {
            var kit = FeedbackJson.Parse(File.ReadAllText(PathOf(_kitFile)), _kitFile);
            var demo = FeedbackJson.Parse(File.ReadAllText(PathOf(_demoFile)), _demoFile);

            Assert.That(demo.Find("enemyStomped").HitStop, Is.EqualTo(HitStopSpec.MediumId).And.Not.EqualTo(kit.Find("enemyStomped").HitStop));
            Assert.That(demo.Find("coinTaken").HasRumble, Is.True);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "action3d", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/action3d exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
