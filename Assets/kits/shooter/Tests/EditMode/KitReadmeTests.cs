using System;
using System.IO;
using System.Linq;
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
        public void TheReadmeNamesTheSubscriptionMembers()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + nameof(GameSignal<object>.Value) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameSignal<object>.HasValue) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameSignal<object>.Changed) + "`"));
            Assert.That(readme, Does.Contain("`ModeStatus." + nameof(GameKit.Core.ModeStatus.Detail) + "`"));
            Assert.That(readme, Does.Contain("GameSignals.HudModel.Changed += Bind;"));
        }

        // 進行の型 (Spec・モードの状態・キーの定数) を README に並べると、型を足すたびに README も直すことになり正本が二つになるため、名前を出さずに正本の場所だけを書く。
        [Test]
        public void TheReadmeNamesNoGameFlowType()
        {
            var readme = ReadReadme();
            var named = typeof(Shooter.Core.HoldActionKeys).Assembly.GetExportedTypes()
                .Select(type => type.Name.Split('`')[0])
                .Distinct()
                .Where(name => readme.Contains("`" + name + "`", StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.That(named, Is.Empty);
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
    }
}
