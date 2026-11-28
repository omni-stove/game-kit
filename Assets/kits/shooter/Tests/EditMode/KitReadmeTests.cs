using System.IO;
using Shooter.Editor;
using Shooter.Runtime;
using NUnit.Framework;

namespace Shooter.Tests.EditMode
{
    public sealed class KitReadmeTests
    {
        private static string ReadReadme()
        {
            return File.ReadAllText(ShooterKitRoot.PhysicalPath(ShooterKitRoot.BundledPath("README.md")));
        }

        [Test]
        public void TheReadmePointsAtTheGameSignalsSourceInsteadOfListingThem()
        {
            var readme = ReadReadme();
            const string source = "Scripts/Runtime/GameSignals.cs";

            Assert.That(readme, Does.Contain("`" + source + "`"));
            Assert.That(File.Exists(ShooterKitRoot.PhysicalPath(ShooterKitRoot.BundledPath(source))), Is.True);
            Assert.That(readme, Does.Not.Contain("| `" + nameof(GameSignals.LocalPlayer) + "` |"));
        }

        [Test]
        public void TheReadmeNamesTheSubscriptionMembers()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + nameof(GameSignal<object>.Value) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameSignal<object>.HasValue) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameSignal<object>.Changed) + "`"));
            Assert.That(readme, Does.Contain("`ModeStatus." + nameof(GameKit.Core.ModeStatus.Detail) + "`"));
            Assert.That(readme, Does.Contain("GameSignals.HudModel.Changed += Bind;"));
        }

        // README が名前空間を書いた型は、書いたとおりの名前空間にある。移したときに文書だけ古いまま残さないため。
        [TestCase(typeof(GameKit.Core.ModeStatus), "GameKit.Core の `ModeStatus`")]
        [TestCase(typeof(GameKit.Core.TeamPalette), "GameKit.Core の `TeamPalette`")]
        [TestCase(typeof(GameKit.Core.WalletStatus), "GameKit.Core の `WalletStatus`")]
        [TestCase(typeof(GameKit.Core.AccessibilitySettings), "GameKit.Core の `AccessibilitySettings`")]
        [TestCase(typeof(GameKit.Core.LocalizedText), "`LocalizedText` (GameKit.Core)")]
        [TestCase(typeof(GameKit.Runtime.ICloudSaveBackend), "`ICloudSaveBackend` (GameKit.Runtime)")]
        [TestCase(typeof(GameKit.Runtime.ControlSettingsStore), "GameKit.Runtime の `ControlSettingsStore`")]
        public void TheReadmeNamesTheNamespaceTheTypeIsIn(System.Type type, string written)
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain(written));
            Assert.That(written, Does.Contain(type.Namespace + " ").Or.Contain("(" + type.Namespace + ")"));
            Assert.That(written, Does.Contain("`" + type.Name + "`"));
        }

        [Test]
        public void TheModeDetailTypesAreWhereTheReadmeSays()
        {
            var readme = ReadReadme();

            Assert.That(typeof(GameKit.Core.ModeSession).Namespace, Is.EqualTo("GameKit.Core"));
            Assert.That(typeof(ExtractionStatus).Namespace, Is.EqualTo("Shooter.Runtime"));
            Assert.That(typeof(Shooter.Core.DominationStatus).Namespace, Is.EqualTo("Shooter.Core"));
            Assert.That(readme, Does.Contain("`ModeSession` は GameKit.Core に、`ExtractionStatus` は `Shooter.Runtime` に、ほかの `Detail` の型は `Shooter.Core` にある。"));
        }

        [Test]
        public void TheReadmeInstallsTheVersionsOfThePackages()
        {
            var readme = ReadReadme();
            var shooter = File.ReadAllText(ShooterKitRoot.PhysicalPath(ShooterKitRoot.BundledPath("package.json")));

            Assert.That(shooter, Does.Contain("\"version\": \"0.2.0\""));
            Assert.That(shooter, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            Assert.That(readme, Does.Contain("path=/Assets/kits/core#v0.2.0"));
            Assert.That(readme, Does.Contain("path=/Assets/kits/shooter#v0.2.0"));
            Assert.That(readme, Does.Not.Contain("#v0.1.0"));
        }

        [Test]
        public void TheReadmeNamesTheLeanHoldModeKey()
        {
            Assert.That(Shooter.Core.HoldActionKeys.Lean, Is.EqualTo("lean"));
            Assert.That(ReadReadme(), Does.Contain("`HoldActionKeys.Lean`"));
        }
    }
}
