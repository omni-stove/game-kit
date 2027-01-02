using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // 配る sounds.json と touch-controls.json が誤り無く読め、ブートストラップが鳴らすキーと操作をすべて持つかを確かめる。
    // 読めないと行の無い組や既定の並べ方で続き、欠けたキーは警告だけで鳴らないので、どちらも遊んでいて気付きにくいため。
    public sealed class ShippedSoundsTests
    {
        private const string _kitSounds = "Resources/Action3D/sounds.json";
        private const string _demoSounds = "Samples~/Demo/Resources/Action3DDemo/sounds.json";
        private const string _kitFeedback = "Resources/Action3D/feedback.json";
        private const string _demoFeedback = "Samples~/Demo/Resources/Action3DDemo/feedback.json";
        private const string _kitTouch = "Resources/Action3D/touch-controls.json";

        // Action3D.Runtime.SoundKeys.All の写し。Core のテストは Runtime を参照できないので、ここに書く。
        private static readonly string[] _keys =
        {
            "jump", "pound", "coin", "star", "doorOpened", "stomp", "hurt", "fell", "won", "lost",
        };

        // 続けて出る音。控えめな上限と間引きを付ける。
        private static readonly string[] _repeated = { "jump", "coin", "stomp", "hurt" };

        [TestCase(_kitSounds)]
        [TestCase(_demoSounds)]
        public void TheShippedSoundsReadAndHaveEveryKey(string file)
        {
            var spec = SoundJson.Parse(File.ReadAllText(PathOf(file)), file);

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(_keys));
            foreach (var key in _repeated)
            {
                var entry = spec.Find(key);
                Assert.That(entry.HasVoiceLimit, Is.True, key + " has a voice limit");
                Assert.That(entry.MaxVoices, Is.LessThanOrEqualTo(4), key);
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.3f), key);
            }
        }

        [TestCase(_kitFeedback, _kitSounds)]
        [TestCase(_demoFeedback, _demoSounds)]
        public void EveryFeedbackSoundIsInTheSoundsNextToIt(string feedbackFile, string soundsFile)
        {
            var feedback = FeedbackJson.Parse(File.ReadAllText(PathOf(feedbackFile)), feedbackFile);
            var sounds = SoundJson.Parse(File.ReadAllText(PathOf(soundsFile)), soundsFile);

            Assert.That(feedback.Find("enemyStomped").Sound, Is.EqualTo("stomp"));
            Assert.That(feedback.Find("playerHurt").Sound, Is.EqualTo("hurt"));
            Assert.That(feedback.Find("fell").Sound, Is.EqualTo("fell"));
            Assert.That(feedback.Find("starTaken").Sound, Is.EqualTo("star"));
            Assert.That(feedback.Find("coinTaken").Sound, Is.EqualTo("coin"));
            Assert.That(feedback.Find("won").Sound, Is.EqualTo("won"));
            Assert.That(feedback.Find("lost").Sound, Is.EqualTo("lost"));
            Assert.That(feedback.Find("poundLanded").HasSound, Is.False, "the pound sound plays when it starts");
            Assert.That(feedback.Find("lifeLost").HasSound, Is.False);
            foreach (var entry in feedback.Feedbacks.Where(f => f.HasSound))
            {
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key);
            }
        }

        // Action3D.Runtime.Controls の名前の写し。Restart は Pause と同じパッドの Start に当たるので、ボタンを分けない。
        [Test]
        public void TheKitTouchControlsMoveLookJumpPoundAndPause()
        {
            var spec = TouchControlsJson.Parse(File.ReadAllText(PathOf(_kitTouch)), _kitTouch);

            Assert.That(spec.Sticks.Select(s => (s.Id, s.Action)), Is.EqualTo(new[] { ("move", "Move"), ("look", "Look") }));
            Assert.That(spec.Buttons.Select(b => (b.Id, b.Action)), Is.EqualTo(new[] { ("jump", "Jump"), ("pound", "Pound"), ("pause", "Pause") }));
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
