using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea UiArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ScreenSafeArea),
                typeof(ScreenStack),
                typeof(ScreenStackEntry),
                typeof(ScreenStackChange),
                typeof(ScreenStackChangeKind),
                typeof(ConfirmRequest),
                typeof(ConfirmAnswer),
                typeof(ConfirmDialog),
            },
            new[]
            {
                typeof(ScreenSafeArea),
                typeof(ScreenStack),
                typeof(ConfirmRequest),
                typeof(ConfirmDialog),
            });

        [Test]
        public void TheUiFlowHoldsNoDisplayText()
        {
            foreach (var type in UiArea.Types)
            {
                foreach (var property in type.GetProperties())
                {
                    Assert.That(property.Name, Does.Not.EndWith("Text").And.Not.EndWith("Label").And.Not.EndWith("Title"), type.Name);
                    Assert.That(property.PropertyType.Namespace ?? string.Empty, Does.Not.StartWith("UnityEngine"), type.Name + "." + property.Name);
                }
            }
        }
    }
}
