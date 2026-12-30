using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AreaSettlerTests
    {
        private const string _plain = "area.plain";
        private const string _town = "area.town";

        [Test]
        public void TheFirstAreaSettlesAtOnce()
        {
            var settler = new AreaSettler();

            Assert.That(settler.Tick(_plain, 0f, 2f), Is.True);
            Assert.That(settler.Current, Is.EqualTo(_plain));
        }

        [Test]
        public void ANewAreaSettlesAfterStayingInIt()
        {
            var settler = In(_plain);

            Assert.That(settler.Tick(_town, 1f, 2f), Is.False, "the time before entering does not count");
            Assert.That(settler.Tick(_town, 1f, 2f), Is.False);
            Assert.That(settler.Tick(_town, 1f, 2f), Is.True);
            Assert.That(settler.Current, Is.EqualTo(_town));
            Assert.That(settler.Tick(_town, 5f, 2f), Is.False);
        }

        [Test]
        public void GoingBackStartsTheCountAgain()
        {
            var settler = In(_plain);
            settler.Tick(_town, 0f, 2f);
            settler.Tick(_town, 1.5f, 2f);
            settler.Tick(_plain, 0.1f, 2f);
            settler.Tick(_town, 0.1f, 2f);

            Assert.That(settler.Tick(_town, 1.5f, 2f), Is.False);
            Assert.That(settler.Current, Is.EqualTo(_plain));
        }

        [Test]
        public void LeavingEveryAreaSettlesToo()
        {
            var settler = In(_town);
            settler.Tick(null, 0f, 2f);

            Assert.That(settler.Tick(string.Empty, 2f, 2f), Is.True);
            Assert.That(settler.Current, Is.Empty);
        }

        [Test]
        public void WithoutAWaitTheAreaChangesAtOnce()
        {
            Assert.That(In(_plain).Tick(_town, 0f, 0f), Is.True);
        }

        [Test]
        public void InvalidTimesAreRejected()
        {
            var settler = new AreaSettler();

            Assert.Throws<ArgumentOutOfRangeException>(() => settler.Tick(_town, -1f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => settler.Tick(_town, 1f, float.NaN));
        }

        private static AreaSettler In(string areaId)
        {
            var settler = new AreaSettler();
            settler.Tick(areaId, 0f, 2f);
            return settler;
        }
    }
}
