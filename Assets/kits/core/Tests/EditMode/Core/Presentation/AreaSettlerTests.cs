using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AreaSettlerTests
    {
        private const string Plain = "area.plain";
        private const string Town = "area.town";

        [Test]
        public void TheFirstAreaSettlesAtOnce()
        {
            var settler = new AreaSettler();

            Assert.That(settler.Tick(Plain, 0f, 2f), Is.True);
            Assert.That(settler.Current, Is.EqualTo(Plain));
        }

        [Test]
        public void ANewAreaSettlesAfterStayingInIt()
        {
            var settler = In(Plain);

            Assert.That(settler.Tick(Town, 1f, 2f), Is.False, "the time before entering does not count");
            Assert.That(settler.Tick(Town, 1f, 2f), Is.False);
            Assert.That(settler.Tick(Town, 1f, 2f), Is.True);
            Assert.That(settler.Current, Is.EqualTo(Town));
            Assert.That(settler.Tick(Town, 5f, 2f), Is.False);
        }

        [Test]
        public void GoingBackStartsTheCountAgain()
        {
            var settler = In(Plain);
            settler.Tick(Town, 0f, 2f);
            settler.Tick(Town, 1.5f, 2f);
            settler.Tick(Plain, 0.1f, 2f);
            settler.Tick(Town, 0.1f, 2f);

            Assert.That(settler.Tick(Town, 1.5f, 2f), Is.False);
            Assert.That(settler.Current, Is.EqualTo(Plain));
        }

        [Test]
        public void LeavingEveryAreaSettlesToo()
        {
            var settler = In(Town);
            settler.Tick(null, 0f, 2f);

            Assert.That(settler.Tick(string.Empty, 2f, 2f), Is.True);
            Assert.That(settler.Current, Is.Empty);
        }

        [Test]
        public void WithoutAWaitTheAreaChangesAtOnce()
        {
            Assert.That(In(Plain).Tick(Town, 0f, 0f), Is.True);
        }

        [Test]
        public void InvalidTimesAreRejected()
        {
            var settler = new AreaSettler();

            Assert.Throws<ArgumentOutOfRangeException>(() => settler.Tick(Town, -1f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => settler.Tick(Town, 1f, float.NaN));
        }

        private static AreaSettler In(string areaId)
        {
            var settler = new AreaSettler();
            settler.Tick(areaId, 0f, 2f);
            return settler;
        }
    }
}
