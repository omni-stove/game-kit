using GameKit.Core.Surfaces;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SurfaceMaterialIdTests
    {
        [Test]
        public void TheDefaultIdKeepsItsShooterKitValue()
        {
            Assert.That(SurfaceMaterialId.DefaultId, Is.EqualTo("default"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\t\n")]
        public void ABlankIdIsTheDefault(string id)
        {
            Assert.That(SurfaceMaterialId.Normalize(id), Is.EqualTo("default"));
            Assert.That(SurfaceMaterialId.IsDefault(id), Is.True);
        }

        [TestCase("  glass ", "glass")]
        [TestCase("metal", "metal")]
        [TestCase("Metal", "Metal")]
        [TestCase(" wet concrete ", "wet concrete")]
        public void AnIdIsTrimmedAndKeepsItsCase(string id, string expected)
        {
            Assert.That(SurfaceMaterialId.Normalize(id), Is.EqualTo(expected));
        }

        [Test]
        public void OnlyTheExactDefaultIdIsTheDefault()
        {
            Assert.That(SurfaceMaterialId.IsDefault(" default "), Is.True);
            Assert.That(SurfaceMaterialId.IsDefault("Default"), Is.False);
            Assert.That(SurfaceMaterialId.IsDefault("metal"), Is.False);
        }
    }
}
