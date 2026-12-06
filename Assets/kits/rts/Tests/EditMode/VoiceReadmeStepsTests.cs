using System.IO;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Runtime;

namespace Rts.Tests
{
    // README の「声で遊ぶ」の手順が名指す部品とキーが実在するかだけを見る。
    public sealed class VoiceReadmeStepsTests
    {
        [Test]
        public void TheNamedComponentsExist()
        {
            var readme = Read();

            Assert.That(readme, Does.Contain("`" + typeof(VoiceControl).FullName + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(VoiceControl) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(VoiceView) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(WhisperSpeechRecognizer) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(FixedSpeechRecognizer) + "`"));
            Assert.That(readme, Does.Contain(VoiceHudKeys.DefaultOrderKeyPrefix.Substring(0, "rts.voice.hud.".Length)));
        }

        [Test]
        public void TheNamedPushToTalkKeyIsTheDefault()
        {
            Assert.That(Read(), Does.Contain("V を押している間"));
            Assert.That(VoiceCaptureSpec.Default.PushToTalkBinding, Is.EqualTo("<Keyboard>/v"));
        }

        private static string Read()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/rts exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
