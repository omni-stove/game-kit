using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] TimeOfDayTypes =
        {
            typeof(TimeOfDayController),
        };

        [Test]
        public void TheTimeOfDayControllerUsesTheCoreLogTag()
        {
            Assert.That(TimeOfDayController.LogTag, Is.EqualTo("[TimeOfDay]"));
        }
    }
}
