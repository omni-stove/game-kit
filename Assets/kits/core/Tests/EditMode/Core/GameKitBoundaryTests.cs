using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameKit.Navigation;
using GameKit.Net;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        private static readonly Type[] _kitTypes =
        {
            typeof(JsonNode),
            typeof(ServerDataJson),
            typeof(TimeScaleArbitration),
            typeof(IWorldCollision),
            typeof(WorldGeometry),
            typeof(INavigation),
            typeof(MeshNavigation),
            typeof(UdpMatchTransport),
            typeof(RebindSlot),
            typeof(CloudSaveMerge),
        };

        [TestCaseSource(nameof(KitTypesWithTheirNamespace))]
        public void KitTypeLivesInItsGameKitNamespace(Type type, string expected)
        {
            Assert.That(type.Namespace, Is.EqualTo(expected));
        }

        [TestCaseSource(nameof(KitHelpers))]
        public void KitHelperIsPublicForEveryGame(Type type)
        {
            Assert.That(type.IsPublic, Is.True);
        }

        [Test]
        public void KitAssembliesReferenceNoGameAndNoEngine()
        {
            foreach (var assembly in _kitTypes.Select(t => t.Assembly).Distinct())
            {
                var references = assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

                Assert.That(references, Has.None.StartsWith("Shooter."), assembly.GetName().Name);
                Assert.That(references, Has.None.StartsWith("UnityEngine"), assembly.GetName().Name);
                Assert.That(references, Has.None.StartsWith("UnityEditor"), assembly.GetName().Name);
            }
        }

        [Test]
        public void KitAssembliesShareTheirInternalsWithNoGame()
        {
            foreach (var assembly in _kitTypes.Select(t => t.Assembly).Distinct())
            {
                var friends = assembly.GetCustomAttributes<InternalsVisibleToAttribute>().Select(a => a.AssemblyName).ToArray();

                Assert.That(friends, Has.None.StartsWith("Shooter."), assembly.GetName().Name);
            }
        }

        [Test]
        public void KitTypesDeclareNoShooterNamespace()
        {
            foreach (var assembly in _kitTypes.Select(t => t.Assembly).Distinct())
            {
                var namespaces = assembly.GetTypes().Select(t => t.Namespace).Where(n => n != null).Distinct().ToArray();

                Assert.That(namespaces, Has.None.StartsWith("Shooter"), assembly.GetName().Name);
            }
        }

        [Test]
        public void ReplayFileTextStaysInsideTheKit()
        {
            var text = typeof(ReplayFile).GetMethod("Text", BindingFlags.NonPublic | BindingFlags.Static);

            Assert.That(text, Is.Not.Null);
            Assert.That(text.IsAssembly, Is.True);
        }

        [Test]
        public void ReplaySpecKeepsTheShooterKitDefaultFreeSpeed()
        {
            Assert.That(ReplaySpec.DefaultFreeSpeed, Is.EqualTo(6f));
        }

        [Test]
        public void ReplaySpecKeepsTheShooterKitDefaultMaxReplays()
        {
            Assert.That(ReplaySpec.DefaultMaxReplays, Is.EqualTo(20));
        }

        private static IEnumerable<TestCaseData> KitTypesWithTheirNamespace()
        {
            return Areas().SelectMany(area => area.Types.Select(type => new TestCaseData(type, area.Namespace)));
        }

        private static IEnumerable<TestCaseData> KitHelpers()
        {
            return Areas().SelectMany(area => area.PublicHelpers.Select(type => new TestCaseData(type)));
        }

        // 分野ごとの partial のファイルが KitArea の static フィールドを足すだけで済むよう、ここに一覧を書かずリフレクションで集める。
        // フィールドはリフレクションでしか読まないので、private だと未使用の警告になる。internal にして NonPublic で拾う。
        private static IEnumerable<KitArea> Areas()
        {
            return typeof(GameKitBoundaryTests)
                .GetFields(BindingFlags.NonPublic | BindingFlags.Static)
                .Where(field => field.FieldType == typeof(KitArea))
                .OrderBy(field => field.Name, StringComparer.Ordinal)
                .Select(field => (KitArea)field.GetValue(null));
        }

        internal sealed class KitArea
        {
            public KitArea(string @namespace, Type[] types, Type[] publicHelpers)
            {
                Namespace = @namespace;
                Types = types;
                PublicHelpers = publicHelpers;
            }

            public string Namespace { get; }

            public Type[] Types { get; }

            public Type[] PublicHelpers { get; }
        }
    }
}
