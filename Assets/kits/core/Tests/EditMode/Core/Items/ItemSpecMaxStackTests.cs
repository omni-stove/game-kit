using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ItemSpecMaxStackTests
    {
        private const string _id = "00000000-0000-4000-8000-000000000001";

        [TestCase(1)]
        [TestCase(99)]
        [TestCase(65535)]
        public void AStackFromOneToTheLimitIsKept(int maxStack)
        {
            Assert.That(ItemSpec.CheckMaxStack(maxStack, nameof(maxStack)), Is.EqualTo(maxStack));
            Assert.That(new ItemSpec(_id, maxStack: maxStack).MaxStack, Is.EqualTo(maxStack));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(65536)]
        public void AStackOutsideTheLimitIsRefusedWithTheGivenName(int maxStack)
        {
            var error = Assert.Throws<ArgumentOutOfRangeException>(() => ItemSpec.CheckMaxStack(maxStack, "items[2].maxStack"));

            Assert.That(error.ParamName, Is.EqualTo("items[2].maxStack"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ItemSpec(_id, maxStack: maxStack));
        }

        [Test]
        public void TheLimitFitsTheStackCountOnTheWire()
        {
            Assert.That(ItemSpec.MaxStackLimit, Is.EqualTo(65535));
        }
    }
}
