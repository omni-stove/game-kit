using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] UiTypes =
        {
            typeof(SafeAreaScreen),
            typeof(SafeAreaFitter),
            typeof(ConfirmDialogState),
            typeof(ConfirmDialogView),
            typeof(StandInConfirmDialogView),
            typeof(ConfirmDialogPresenter),
        };

        [Test]
        public void TheConfirmDialogPresenterHoldsNoUiType()
        {
            var fields = typeof(ConfirmDialogPresenter).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var namespaces = fields.Select(field => field.FieldType.Namespace ?? string.Empty).ToArray();

            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UI"));
            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UIElements"));
            Assert.That(namespaces, Has.None.StartsWith("TMPro"));
        }
    }
}
