using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class KitLogTests
    {
        [Test]
        public void AMissingInputNamesItsResourcePath()
        {
            Assert.That(
                KitLog.InputMissing("[Rpg]", "Rpg/screen-input"),
                Is.EqualTo("[Rpg] no input actions at Resources/Rpg/screen-input.json; the game cannot be played"));
        }

        [Test]
        public void RejectedInputNamesTheAssetAndTheReason()
        {
            Assert.That(
                KitLog.InputRejected("[Adv]", "input", "no map"),
                Is.EqualTo("[Adv] the input actions 'input' could not be used: no map"));
        }

        [Test]
        public void RejectedStringsShowTheKeysInstead()
        {
            Assert.That(
                KitLog.StringsRejected("[Rts]", "strings", "line 1: expected '{'"),
                Is.EqualTo("[Rts] the strings 'strings' could not be read (line 1: expected '{'); showing the keys instead"));
        }

        [Test]
        public void EveryLineNeedsATag()
        {
            Assert.Throws<ArgumentNullException>(() => KitLog.InputMissing(null, "Rpg/input"));
            Assert.Throws<ArgumentNullException>(() => KitLog.InputRejected(null, "input", "broken"));
            Assert.Throws<ArgumentNullException>(() => KitLog.StringsRejected(null, "strings", "broken"));
        }
    }
}
