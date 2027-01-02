using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] SettingsMenuScreenTypes =
        {
            typeof(SettingsMenuText),
            typeof(SettingsMenuViewRow),
            typeof(SettingsMenuViewState),
            typeof(SettingsMenuView),
            typeof(StandInSettingsMenuView),
            typeof(SettingsMenuInput),
            typeof(SettingsMenuPresenter),
            typeof(SettingsMenuScreen),
        };

        [Test]
        public void TheSettingsMenuPresenterHoldsNoUiType()
        {
            var fields = typeof(SettingsMenuPresenter).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var namespaces = fields.Select(field => field.FieldType.Namespace ?? string.Empty).ToArray();

            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UI"));
            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UIElements"));
            Assert.That(namespaces, Has.None.StartsWith("TMPro"));
        }
    }
}
