using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] KitHostTypes =
        {
            typeof(KitHost),
            typeof(KitHostOptions),
            typeof(KitHostParts),
        };

        // 起動の部品はキットの進行に入らないので、表示の文と UI の型を持たず、差し替えられる部品だけをつなぐ。
        [Test]
        public void TheKitHostHoldsNoUiType()
        {
            var fields = typeof(KitHost).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var namespaces = fields.Select(field => field.FieldType.Namespace ?? string.Empty).ToArray();

            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UI"));
            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UIElements"));
            Assert.That(namespaces, Has.None.StartsWith("TMPro"));
        }

        [Test]
        public void EveryKitHostPartIsInAll()
        {
            var all = Enum.GetValues(typeof(KitHostParts)).Cast<KitHostParts>().Where(part => part != KitHostParts.None && part != KitHostParts.All);

            Assert.That(all.Aggregate(KitHostParts.None, (sum, part) => sum | part), Is.EqualTo(KitHostParts.All));
        }
    }
}
