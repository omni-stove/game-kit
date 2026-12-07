using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace Project.Build.Tests
{
    public sealed class ManagedStrippingTests
    {
        // Medium 以上にしないのは、型を名前で探すサードパーティのコードを link.xml なしで残すため。
        [Test]
        public void TheStandaloneBuildStripsAtLow()
        {
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Standalone), Is.EqualTo(ManagedStrippingLevel.Low));
        }

        [Test]
        public void TheWebBuildStripsAtLow()
        {
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL), Is.EqualTo(ManagedStrippingLevel.Low));
        }
    }
}
