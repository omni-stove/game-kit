using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // Unity の EditMode テストと dotnet/Platformer.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class InputFrameBytesTests
    {
        [Test]
        public void EveryButtonAndTheExactStickComeBack()
        {
            var input = new InputFrame(0.3141592f, true, true, true, true);

            var back = InputFrameBytes.Read(InputFrameBytes.ToBytes(input));

            Assert.That(back.Horizontal, Is.EqualTo(0.3141592f));
            Assert.That(back.JumpPressed, Is.True);
            Assert.That(back.JumpHeld, Is.True);
            Assert.That(back.Dash, Is.True);
            Assert.That(back.Attack, Is.True);
        }

        [Test]
        public void HoldingTheJumpWithoutPressingItIsKeptApartFromAPress()
        {
            var held = InputFrameBytes.Read(InputFrameBytes.ToBytes(new InputFrame(-1f, false, true, false)));
            var none = InputFrameBytes.Read(InputFrameBytes.ToBytes(InputFrame.None));

            Assert.That(held.Horizontal, Is.EqualTo(-1f));
            Assert.That(held.JumpHeld, Is.True);
            Assert.That(held.JumpPressed || held.Dash || held.Attack, Is.False);
            Assert.That(none.Horizontal, Is.Zero);
            Assert.That(none.JumpPressed || none.JumpHeld || none.Dash || none.Attack, Is.False);
        }

        [Test]
        public void TheBytesAreTheStickBitsThenTheButtons()
        {
            var bytes = InputFrameBytes.ToBytes(new InputFrame(1f, false, false, true, true));

            Assert.That(bytes, Has.Length.EqualTo(InputFrameBytes.Size));
            Assert.That(BitConverter.ToSingle(LittleEndian(bytes), 0), Is.EqualTo(1f));
            Assert.That((int)bytes[4], Is.EqualTo(InputFrame.DashPress | InputFrame.AttackPress));
        }

        [Test]
        public void TooFewBytesAreRefused()
        {
            Assert.Throws<ArgumentException>(() => InputFrameBytes.Write(InputFrame.None, new byte[InputFrameBytes.Size - 1]));
            Assert.Throws<ArgumentException>(() => InputFrameBytes.Read(new byte[InputFrameBytes.Size - 1]));
        }

        private static byte[] LittleEndian(byte[] bytes)
        {
            var copy = new byte[4];
            Array.Copy(bytes, copy, 4);
            if (!BitConverter.IsLittleEndian)
            {
                Array.Reverse(copy);
            }

            return copy;
        }
    }
}
