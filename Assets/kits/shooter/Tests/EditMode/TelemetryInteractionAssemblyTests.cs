using System;
using System.Linq;
using System.Reflection;
using Shooter.Runtime;
using NUnit.Framework;

namespace Shooter.Tests.EditMode
{
    public sealed class TelemetryInteractionAssemblyTests
    {
        [TestCase(typeof(TelemetryHost))]
        [TestCase(typeof(ClientTelemetry))]
        [TestCase(typeof(MatchSummaryReporter))]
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

        [TestCase("CrashCapture")]
        [TestCase("GyroLook")]
        [TestCase("GyroLookLog")]
        [TestCase("CoopInteractable")]
        [TestCase("CoopInteractableDefinition")]
        public void TheTypesMovedToTheCoreKitAreGoneFromTheShooterKit(string typeName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name.StartsWith("Shooter.", StringComparison.Ordinal))
                {
                    Assert.That(assembly.GetType("Shooter.Runtime." + typeName, false), Is.Null, $"{assembly.GetName().Name} still has {typeName}");
                }
            }
        }

        [Test]
        public void TheClientTelemetryCapturesCrashesWithTheCoreKit()
        {
            var crashes = typeof(ClientTelemetry).GetProperty(nameof(ClientTelemetry.Crashes)).PropertyType;

            Assert.That(crashes, Is.EqualTo(typeof(GameKit.Runtime.CrashCapture)));
        }

        [Test]
        public void TheCoopDoorOpensOnTheGroupHoldOfTheCoreKit()
        {
            var interactable = typeof(CoopDoor).GetProperty(nameof(CoopDoor.Interactable)).PropertyType;

            Assert.That(interactable, Is.EqualTo(typeof(GameKit.Runtime.GroupHoldInteractable)));
            Assert.That(typeof(GameKit.Runtime.IGroupHoldPresserResolver).IsAssignableFrom(typeof(PlayerGroupHoldPresser)), Is.True);
        }

        [TestCase("Shooter.Telemetry")]
        [TestCase("Shooter.Interaction")]
        public void TheRuntimeAssemblyDoesNotDependOnTheSplitAssembly(string split)
        {
            Assert.That(ReferencedNames(typeof(GameBootstrap).Assembly), Has.No.Member(split));
        }

        [TestCase(typeof(TelemetryHost))]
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
            var install = typeof(TelemetryHost).GetMethod("InstallOnLoad", BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(install, Is.Not.Null);
            Assert.That(install.IsDefined(typeof(UnityEngine.RuntimeInitializeOnLoadMethodAttribute), false), Is.True);
        }

        private static string[] ReferencedNames(Assembly assembly)
        {
            return assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
        }
    }
}
