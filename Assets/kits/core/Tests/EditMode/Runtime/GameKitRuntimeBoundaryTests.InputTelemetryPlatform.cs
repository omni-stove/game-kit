using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] InputTelemetryPlatformTypes =
        {
            typeof(StickDeadzoneApplier),
            typeof(StickDeadzoneLog),
            typeof(InputKeyLabels),
            typeof(ClientTelemetry),
            typeof(MatchSummaryReporter),
            typeof(TelemetryHost),
            typeof(TelemetryHostLog),
            typeof(MovingPlatform),
            typeof(MovingPlatformSettings),
            typeof(MovingPlatformLog),
            typeof(PlatformCallZone),
            typeof(IRideablePlatform),
        };

        [Test]
        public void InputTelemetryAndPlatformPartsTakeNoShooterType()
        {
            foreach (var type in InputTelemetryPlatformTypes)
            {
                var signatures = type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
                    .Concat(type.GetMethods().SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
                    .Concat(type.GetProperties().Select(p => p.PropertyType));

                Assert.That(signatures.Select(t => t.Namespace ?? string.Empty), Has.None.StartsWith("Shooter"), type.Name);
            }
        }

        [Test]
        public void TheMovedPartsKeepTheirLogTags()
        {
            Assert.That(StickDeadzoneLog.LogTag, Is.EqualTo("[Input]"));
            Assert.That(MovingPlatformLog.LogTag, Is.EqualTo("[MovingPlatform]"));
            Assert.That(MovingPlatform.LogTag, Is.EqualTo(MovingPlatformLog.LogTag));
            Assert.That(TelemetryHostLog.LogTag, Is.EqualTo("[Telemetry]"));
        }

        [Test]
        public void TheMovingPlatformMovesBeforeTheDefaultOrder()
        {
            Assert.That(MovingPlatform.ExecutionOrder, Is.EqualTo(-100));
            Assert.That(typeof(IRideablePlatform).IsAssignableFrom(typeof(MovingPlatform)), Is.True);
        }
    }
}
