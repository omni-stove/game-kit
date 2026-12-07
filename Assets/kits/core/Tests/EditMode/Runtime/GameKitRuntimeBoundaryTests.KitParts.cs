using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] KitPartTypes =
        {
            typeof(AudioClipOverrides),
            typeof(DataFileSet),
            typeof(KitControls),
            typeof(KitDataPaths),
            typeof(KitStartup),
            typeof(LoadingCurtain),
            typeof(RigBones),
            typeof(SceneCamera),
            typeof(StandIns),
            typeof(UnityObjects),
            typeof(ViewTable<,>),
        };

        [Test]
        public void TheKitHelpersAreStaticClasses()
        {
            foreach (var type in new[]
            {
                typeof(AudioClipOverrides), typeof(KitDataPaths), typeof(KitStartup), typeof(RigBones), typeof(SceneCamera), typeof(StandIns), typeof(TuningAssets), typeof(UnityObjects),
            })
            {
                Assert.That(type.IsAbstract && type.IsSealed, Is.True, type.Name);
            }
        }

        [Test]
        public void TheLoadingCurtainHoldsNoUiTypeAndNoText()
        {
            var fields = typeof(LoadingCurtain).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var namespaces = fields.Select(field => field.FieldType.Namespace ?? string.Empty).ToArray();

            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UI"));
            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UIElements"));
            Assert.That(namespaces, Has.None.StartsWith("TMPro"));
            Assert.That(
                fields.Where(field => field.IsLiteral && field.FieldType == typeof(string)).Select(field => field.Name),
                Is.EqualTo(new[] { nameof(LoadingCurtain.ObjectName) }),
                "the only string the curtain holds is its object name; the hint comes from the caller");
        }

        [Test]
        public void TheKitControlsAreDisposable()
        {
            Assert.That(typeof(IDisposable).IsAssignableFrom(typeof(KitControls)), Is.True);
            Assert.That(typeof(KitControls).IsSealed, Is.True);
        }
    }
}
