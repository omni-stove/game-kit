using GameKit.Runtime;
using NUnit.Framework;
using Rts.Runtime;
using UnityEngine;

namespace Rts.Tests
{
    public sealed class LookTests
    {
        [Test]
        public void APrefabIsFoundByVisualIdAndFallsBackToTheSharedOne()
        {
            var shared = new GameObject("Shared");
            var soldier = new GameObject("Soldier");
            var ore = new GameObject("Ore");
            try
            {
                var look = new Look(unit: shared, units: new[] { new LookEntry<GameObject>("rts.unit.soldier", soldier) }, sites: new[] { new LookEntry<GameObject>("rts.resource.ore", ore) });

                Assert.That(look.UnitPrefab("rts.unit.soldier"), Is.SameAs(soldier));
                Assert.That(look.UnitPrefab("rts.unit.worker"), Is.SameAs(shared));
                Assert.That(look.UnitPrefab(string.Empty), Is.SameAs(shared));
                Assert.That(look.SitePrefab("rts.resource.ore"), Is.SameAs(ore));
                Assert.That(look.SitePrefab("rts.resource.gem"), Is.Null);
                Assert.That(look.BuildingPrefab("rts.building.barracks"), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(shared);
                Object.DestroyImmediate(soldier);
                Object.DestroyImmediate(ore);
            }
        }

        [Test]
        public void AnEmptyEntryIsSkipped()
        {
            var shared = new GameObject("Shared");
            try
            {
                var look = new Look(tile: shared, tiles: new[] { new LookEntry<GameObject>("rts.terrain.rock", null) });

                Assert.That(look.TilePrefab("rts.terrain.rock"), Is.SameAs(shared));
            }
            finally
            {
                Object.DestroyImmediate(shared);
            }
        }
    }
}
