using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] LoadingTypes =
        {
            typeof(ILoadingScreen),
            typeof(SceneTransitionDriver),
            typeof(SceneTransitionRunner),
        };

        [Test]
        public void TheSceneTransitionRunnerHoldsNoUiType()
        {
            var fields = typeof(SceneTransitionRunner).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var namespaces = fields.Select(field => field.FieldType.Namespace ?? string.Empty).ToArray();

            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UI"));
            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UIElements"));
            Assert.That(namespaces, Has.None.StartsWith("TMPro"));
        }

        [Test]
        public void TheSceneTransitionLogsUnderTheSceneTag()
        {
            Assert.That(SceneTransitionRunner.LogTag, Is.EqualTo("[Scene]"));
        }
    }
}
