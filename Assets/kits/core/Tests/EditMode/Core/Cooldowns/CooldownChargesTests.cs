using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CooldownChargesTests
    {
        [Test]
        public void StartsFullAndUsesOneChargeAtATime()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash", 2, 4f, 0.5f));

            Assert.That(cooldown.Charges, Is.EqualTo(2));
            Assert.That(cooldown.IsFull, Is.True);
            Assert.That(cooldown.Block, Is.EqualTo(CooldownBlock.None));
            Assert.That(cooldown.SecondsUntilReady, Is.EqualTo(0f));

            Assert.That(cooldown.TryUse(), Is.EqualTo(CooldownBlock.None));
            Assert.That(cooldown.Charges, Is.EqualTo(1));
            Assert.That(cooldown.CooldownRemaining, Is.EqualTo(0.5f));
            Assert.That(cooldown.ChargeRemaining, Is.EqualTo(4f));
        }

        [Test]
        public void TheSharedWaitBlocksUseEvenWithChargesLeft()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash", 2, 4f, 0.5f));
            cooldown.TryUse();

            Assert.That(cooldown.Block, Is.EqualTo(CooldownBlock.Cooldown));
            Assert.That(cooldown.CanUse, Is.False);
            Assert.That(cooldown.TryUse(), Is.EqualTo(CooldownBlock.Cooldown));
            Assert.That(cooldown.Charges, Is.EqualTo(1));
            Assert.That(cooldown.SecondsUntilReady, Is.EqualTo(0.5f));

            cooldown.Tick(0.25f);

            Assert.That(cooldown.CooldownRemaining, Is.EqualTo(0.25f));
            Assert.That(cooldown.TryUse(), Is.EqualTo(CooldownBlock.Cooldown));

            cooldown.Tick(0.25f);

            // 待ち時間 0.5 秒が明けたので 2 回目が使え、溜まり始めてから 0.5 秒で次の 1 回まで 4 - 0.5 = 3.5 秒
            Assert.That(cooldown.CooldownRemaining, Is.EqualTo(0f));
            Assert.That(cooldown.ChargeRemaining, Is.EqualTo(3.5f));
            Assert.That(cooldown.TryUse(), Is.EqualTo(CooldownBlock.None));
            Assert.That(cooldown.Charges, Is.EqualTo(0));
        }

        [Test]
        public void ChargesComeBackOneIntervalAtATime()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash", 2, 4f, 0.5f));
            cooldown.TryUse();
            cooldown.Tick(0.5f);
            cooldown.TryUse();
            cooldown.Tick(0.5f);

            // 1 回目を使ってから 1 秒: 待ち時間は明けたが回数が無く、次の 1 回まで 4 - 1 = 3 秒
            Assert.That(cooldown.Block, Is.EqualTo(CooldownBlock.NoCharges));
            Assert.That(cooldown.TryUse(), Is.EqualTo(CooldownBlock.NoCharges));
            Assert.That(cooldown.ChargeElapsed, Is.EqualTo(1f));
            Assert.That(cooldown.ChargeRemaining, Is.EqualTo(3f));
            Assert.That(cooldown.SecondsUntilReady, Is.EqualTo(3f));

            Assert.That(cooldown.Tick(3f), Is.EqualTo(1));
            Assert.That(cooldown.Charges, Is.EqualTo(1));
            Assert.That(cooldown.ChargeElapsed, Is.EqualTo(0f));
            Assert.That(cooldown.ChargeRemaining, Is.EqualTo(4f));
            Assert.That(cooldown.Block, Is.EqualTo(CooldownBlock.None));

            Assert.That(cooldown.Tick(3.5f), Is.EqualTo(0));
            Assert.That(cooldown.Tick(0.5f), Is.EqualTo(1));
            Assert.That(cooldown.Charges, Is.EqualTo(2));
            Assert.That(cooldown.IsFull, Is.True);
            Assert.That(cooldown.ChargeRemaining, Is.EqualTo(0f));
        }

        [Test]
        public void ALongTickRefillsSeveralChargesButNotPastTheMax()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("bomb", 3, 2f));
            cooldown.TryUse();
            cooldown.TryUse();
            cooldown.TryUse();

            // 5 秒で 2 秒ずつ 2 回溜まり、1 秒が次の 1 回へ持ち越される
            Assert.That(cooldown.Tick(5f), Is.EqualTo(2));
            Assert.That(cooldown.Charges, Is.EqualTo(2));
            Assert.That(cooldown.ChargeElapsed, Is.EqualTo(1f));

            // 残り 1 秒で 3 回目が溜まり、満ちたあとの 9 秒は捨てる
            Assert.That(cooldown.Tick(10f), Is.EqualTo(1));
            Assert.That(cooldown.Charges, Is.EqualTo(3));
            Assert.That(cooldown.ChargeElapsed, Is.EqualTo(0f));
            Assert.That(cooldown.Tick(10f), Is.EqualTo(0));
        }

        [Test]
        public void TimeLeftOverAfterFillingIsNotCarriedToTheNextUse()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash", 2, 2f));
            cooldown.TryUse();
            cooldown.Tick(3f);

            Assert.That(cooldown.IsFull, Is.True);

            cooldown.TryUse();

            Assert.That(cooldown.ChargeRemaining, Is.EqualTo(2f));
        }

        [Test]
        public void TheLongerWaitDecidesWhenAnEmptySlotIsReady()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("blink", 1, 2f, 3f));
            cooldown.TryUse();

            // 待ち時間 3 秒と次の 1 回まで 2 秒の長い方
            Assert.That(cooldown.Block, Is.EqualTo(CooldownBlock.Cooldown));
            Assert.That(cooldown.SecondsUntilReady, Is.EqualTo(3f));

            cooldown.Tick(2f);

            Assert.That(cooldown.Charges, Is.EqualTo(1));
            Assert.That(cooldown.Block, Is.EqualTo(CooldownBlock.Cooldown));
            Assert.That(cooldown.SecondsUntilReady, Is.EqualTo(1f));

            cooldown.Tick(1f);

            Assert.That(cooldown.CanUse, Is.True);
        }

        [Test]
        public void WithoutASharedWaitAnEmptySlotSaysNoCharges()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("shot", 1, 0.5f));
            cooldown.TryUse();

            Assert.That(cooldown.CooldownRemaining, Is.EqualTo(0f));
            Assert.That(cooldown.Block, Is.EqualTo(CooldownBlock.NoCharges));
            Assert.That(cooldown.SecondsUntilReady, Is.EqualTo(0.5f));
        }

        [Test]
        public void ResetRefillsAndClearsTheWait()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash", 2, 4f, 0.5f));
            cooldown.TryUse();
            cooldown.Tick(0.25f);

            cooldown.Reset();

            Assert.That(cooldown.Charges, Is.EqualTo(2));
            Assert.That(cooldown.CooldownRemaining, Is.EqualTo(0f));
            Assert.That(cooldown.ChargeElapsed, Is.EqualTo(0f));
            Assert.That(cooldown.CanUse, Is.True);
        }

        [Test]
        public void RefundGivesBackOneChargeAndClearsTheWait()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash", 2, 4f, 0.5f));
            cooldown.TryUse();
            cooldown.Tick(1f);

            cooldown.Refund();

            Assert.That(cooldown.Charges, Is.EqualTo(2));
            Assert.That(cooldown.CooldownRemaining, Is.EqualTo(0f));
            Assert.That(cooldown.ChargeElapsed, Is.EqualTo(0f), "full again, so nothing is charging");
            Assert.That(cooldown.CanUse, Is.True);

            cooldown.Refund();

            Assert.That(cooldown.Charges, Is.EqualTo(2), "a refund does not go past the max");
        }

        [Test]
        public void ARefundThatLeavesItShortKeepsTheChargeTime()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("bomb", 3, 2f, 1f));
            cooldown.TryUse();
            cooldown.Tick(1f);
            cooldown.TryUse();
            cooldown.Tick(0.5f);

            cooldown.Refund();

            Assert.That(cooldown.Charges, Is.EqualTo(2));
            Assert.That(cooldown.CooldownRemaining, Is.EqualTo(0f));
            Assert.That(cooldown.ChargeElapsed, Is.EqualTo(1.5f));
        }

        [Test]
        public void ASpecAlwaysRecharges()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash", 1, 2f));

            Assert.That(cooldown.Recharges, Is.True);
            Assert.That(cooldown.MaxCharges, Is.EqualTo(1));
            Assert.That(cooldown.Spec.Id, Is.EqualTo("dash"));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var cooldown = new CooldownCharges(new CooldownSpec("dash"));

            Assert.Throws<ArgumentNullException>(() => new CooldownCharges(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.Tick(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.Tick(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.Tick(float.PositiveInfinity));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new CooldownSpec(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CooldownSpec("dash", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CooldownSpec("dash", 1, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CooldownSpec("dash", 1, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CooldownSpec("dash", 1, 1f, -0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CooldownSpec("dash", 1, 1f, float.NaN));
            Assert.Throws<ArgumentException>(() => CooldownSpec.UniqueById(new[] { new CooldownSpec("dash"), new CooldownSpec(" dash ") }));
            Assert.Throws<ArgumentNullException>(() => CooldownSpec.UniqueById(null));
        }

        [Test]
        public void TheDefaultsAreOneChargeOneSecondAndNoSharedWait()
        {
            var spec = new CooldownSpec(" dash ");

            Assert.That(spec.Id, Is.EqualTo("dash"));
            Assert.That(spec.MaxCharges, Is.EqualTo(1));
            Assert.That(spec.ChargeSeconds, Is.EqualTo(1f));
            Assert.That(spec.CooldownSeconds, Is.EqualTo(0f));
            Assert.That(CooldownSpec.DefaultCooldowns, Is.Empty);
        }
    }
}
