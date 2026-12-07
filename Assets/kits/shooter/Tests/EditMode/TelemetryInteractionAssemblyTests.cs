using System;
using System.Linq;
using System.Reflection;
using GameKit.Runtime;
using Shooter.Runtime;
using NUnit.Framework;

namespace Shooter.Tests.EditMode
{
    public sealed class TelemetryInteractionAssemblyTests
    {
        [TestCase(typeof(ShooterTelemetry))]
        public void TelemetryTypesLiveInTheTelemetryAssembly(Type type)
        {
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo("Shooter.Telemetry"));
            Assert.That(type.Namespace, Is.EqualTo("Shooter.Runtime"));
        }

        [TestCase(typeof(CoopDoor))]
        [TestCase(typeof(CoopDoorDefinition))]
        [TestCase(typeof(PlayerGroupHoldPresser))]
        public void InteractionTypesLiveInTheInteractionAssembly(Type type)
        {
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo("Shooter.Interaction"));
            Assert.That(type.Namespace, Is.EqualTo("Shooter.Runtime"));
        }

        [TestCase("Shooter.Runtime.CrashCapture")]
        [TestCase("Shooter.Runtime.GyroLook")]
        [TestCase("Shooter.Runtime.GyroLookLog")]
        [TestCase("Shooter.Runtime.CoopInteractable")]
        [TestCase("Shooter.Runtime.CoopInteractableDefinition")]
        [TestCase("Shooter.Runtime.TelemetryHost")]
        [TestCase("Shooter.Runtime.ClientTelemetry")]
        [TestCase("Shooter.Runtime.MatchSummaryReporter")]
        [TestCase("Shooter.Runtime.StickDeadzoneApplier")]
        [TestCase("Shooter.Runtime.StickDeadzoneLog")]
        [TestCase("Shooter.Runtime.InputKeyLabels")]
        [TestCase("Shooter.Runtime.MovingPlatform")]
        [TestCase("Shooter.Runtime.MovingPlatformSettings")]
        [TestCase("Shooter.Runtime.MovingPlatformLog")]
        [TestCase("Shooter.Runtime.PlatformCallZone")]
        [TestCase("Shooter.Runtime.IRideablePlatform")]
        [TestCase("Shooter.Core.PlatformMotion")]
        public void TheTypesMovedToTheCoreKitAreGoneFromTheShooterKit(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name.StartsWith("Shooter.", StringComparison.Ordinal))
                {
                    Assert.That(assembly.GetType(fullName, false), Is.Null, $"{assembly.GetName().Name} still has {fullName}");
                }
            }
        }

        [Test]
        public void TheClientTelemetryCapturesCrashesWithTheCoreKit()
        {
            var crashes = typeof(ClientTelemetry).GetProperty(nameof(ClientTelemetry.Crashes)).PropertyType;

            Assert.That(crashes, Is.EqualTo(typeof(CrashCapture)));
        }

        [Test]
        public void TheCoopDoorOpensOnTheGroupHoldOfTheCoreKit()
        {
            var interactable = typeof(CoopDoor).GetProperty(nameof(CoopDoor.Interactable)).PropertyType;

            Assert.That(interactable, Is.EqualTo(typeof(GroupHoldInteractable)));
            Assert.That(typeof(IGroupHoldPresserResolver).IsAssignableFrom(typeof(PlayerGroupHoldPresser)), Is.True);
        }

        [TestCase("Shooter.Telemetry")]
        [TestCase("Shooter.Interaction")]
        public void TheRuntimeAssemblyDoesNotDependOnTheSplitAssembly(string split)
        {
            Assert.That(ReferencedNames(typeof(GameBootstrap).Assembly), Has.No.Member(split));
        }

        [TestCase(typeof(ShooterTelemetry))]
        [TestCase(typeof(CoopDoor))]
        public void TheSplitAssemblyBuildsOnCoreAndRuntime(Type type)
        {
            var references = ReferencedNames(type.Assembly);

            Assert.That(references, Has.Member("Shooter.Core"));
            Assert.That(references, Has.Member("Shooter.Runtime"));
            Assert.That(references, Has.Member("GameKit.Runtime"));
        }

        [Test]
        public void TheInteractionAssemblyReadsTheInteractInputThroughTheInputSystem()
        {
            Assert.That(ReferencedNames(typeof(CoopDoor).Assembly), Has.Member("Unity.InputSystem"));
        }

        [Test]
        public void TheTelemetryHostStillInstallsOnLoad()
        {
            var install = typeof(ShooterTelemetry).GetMethod("InstallOnLoad", BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(install, Is.Not.Null);
            Assert.That(install.IsDefined(typeof(UnityEngine.RuntimeInitializeOnLoadMethodAttribute), false), Is.True);
        }

        private static string[] ReferencedNames(Assembly assembly)
        {
            return assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
        }
    }
}
