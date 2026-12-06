using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    // マイクを開くテストは端末に依るので、開かずに決まる所だけを確かめる。
    public sealed class VoiceMicrophoneTests
    {
        [TestCase(0, 0, 16000)]
        [TestCase(8000, 48000, 16000)]
        [TestCase(44100, 48000, 44100)]
        [TestCase(8000, 11025, 11025)]
        public void TheRateIsSixteenKilohertzWhenTheDeviceAllowsIt(int min, int max, int expected)
        {
            Assert.That(VoiceMicrophone.ChooseRate(min, max), Is.EqualTo(expected));
        }

        [Test]
        public void AClosedMicrophoneGivesNothing()
        {
            using var microphone = new VoiceMicrophone();
            var output = new List<float>();

            Assert.That(microphone.IsOpen, Is.False);
            Assert.That(microphone.Pump(output), Is.False);
            Assert.That(output, Is.Empty);
        }

        [Test]
        public void TheDeviceListIsNeverNull()
        {
            Assert.That(VoiceMicrophone.Devices, Is.Not.Null);
        }
    }
}
