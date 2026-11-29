using System;
using System.IO;
using System.Linq;
using GameKit.Runtime.Surfaces;
using NUnit.Framework;
using Shooter.Editor;

namespace Shooter.Tests.EditMode
{
    // Unity は m_Script の GUID でスクリプトを引くが、m_EditorClassIdentifier に消した shooter の型名が残ると grep で型の重複が残っているように見えるため、core の型名にそろっていることを確かめる。
    public sealed class SurfaceAssetClassIdentifierTests
    {
        private const string IdentifierKey = "m_EditorClassIdentifier: ";

        private static readonly Type[] _surfaceTypes =
        {
            typeof(SurfaceMaterial),
            typeof(FootstepSurfaceCatalog),
            typeof(SurfaceImpactCatalog),
        };

        private static string[] DemoIdentifiers()
        {
            var demo = ShooterKitRoot.PhysicalPath(ShooterKitRoot.BundledPath("Samples~/Demo"));
            return new[] { "*.unity", "*.asset", "*.prefab" }
                .SelectMany(pattern => Directory.GetFiles(demo, pattern, SearchOption.AllDirectories))
                .SelectMany(File.ReadLines)
                .Select(line => line.Trim())
                .Where(line => line.StartsWith(IdentifierKey, StringComparison.Ordinal))
                .Select(line => line.Substring(IdentifierKey.Length))
                .ToArray();
        }

        [Test]
        public void TheDemoAssetsNameTheSurfaceTypesOfTheCoreKit()
        {
            var identifiers = DemoIdentifiers();
            foreach (var type in _surfaceTypes)
            {
                var core = type.Assembly.GetName().Name + "::" + type.FullName;
                var stale = identifiers
                    .Where(identifier => identifier.EndsWith("." + type.Name, StringComparison.Ordinal) && identifier != core)
                    .Distinct()
                    .ToArray();

                Assert.That(stale, Is.Empty, type.Name);
                Assert.That(identifiers, Does.Contain(core), type.Name);
            }
        }
    }
}
