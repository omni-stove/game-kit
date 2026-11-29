using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea TimeOfDayArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(TimeOfDaySpec),
                typeof(TimeOfDayKeyframe),
                typeof(TimeOfDayLight),
                typeof(TimeOfDayClock),
                typeof(TimeOfDayJson),
                typeof(TimeOfDayLog),
            },
            new[]
            {
                typeof(TimeOfDayClock),
                typeof(TimeOfDayJson),
                typeof(TimeOfDayLog),
            });

        [Test]
        public void TheTimeOfDayKeepsItsFileAndTag()
        {
            Assert.That(TimeOfDayJson.ResourcePath, Is.EqualTo("Tuning/time-of-day"));
            Assert.That(TimeOfDayLog.LogTag, Is.EqualTo("[TimeOfDay]"));
        }
    }
}
