using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] OverheadAndVoiceHudTypes =
        {
            typeof(MapFrame),
            typeof(OverheadCamera),
            typeof(GridMinimap),
            typeof(VoiceView),
            typeof(StandInVoiceView),
            typeof(VoiceHudKeys),
        };

        [Test]
        public void TheOverheadPartsAndTheVoiceHudTakeNoRtsType()
        {
            foreach (var type in OverheadAndVoiceHudTypes)
            {
                var signatures = type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
                    .Concat(type.GetMethods().SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
                    .Concat(type.GetProperties().Select(p => p.PropertyType));

                Assert.That(signatures.Select(t => t.Namespace ?? string.Empty), Has.None.StartsWith("Rts"), type.Name);
            }
        }

        [Test]
        public void TheVoiceViewsArePartsAGameCanReplace()
        {
            Assert.That(typeof(VoiceView).IsAbstract, Is.True);
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(VoiceView)), Is.True);
            Assert.That(typeof(VoiceView).IsAssignableFrom(typeof(StandInVoiceView)), Is.True);
            Assert.That(typeof(VoiceHudKeys).IsSerializable, Is.True);
        }
    }
}
