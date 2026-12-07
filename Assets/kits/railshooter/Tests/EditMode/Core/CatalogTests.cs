using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    // 道筋・敵・ステージの一覧を Id で引く。断り方は IdTable に任せ、ここでは一覧ごとの欄の向け先を見る。
    public sealed class CatalogTests
    {
        private static readonly Vector3[] _points = { Vector3.Zero, new Vector3(0f, 0f, 10f) };
        private static readonly float[] _speeds = { 5f };
        private static readonly RailPath[] _nullPath = { null };

        [Test]
        public void EachCatalogKeepsItsEntriesInOrderAndFindsThemById()
        {
            var first = new RailPath("first", _points, _speeds);
            var second = new RailPath("second", _points, _speeds);
            var paths = new PathCatalog(new List<RailPath> { first, second });

            Assert.That(paths.Paths, Is.EqualTo(new[] { first, second }));
            Assert.That(paths.Find("second"), Is.SameAs(second));
            Assert.That(paths.Contains("first"), Is.True);
            Assert.That(paths.Contains("First"), Is.False);
            Assert.That(paths.Contains(null), Is.False);

            var fighter = EnemyCatalog.Default.FindEnemy(EnemyCatalog.FighterId);
            var warden = EnemyCatalog.Default.FindBoss(EnemyCatalog.WardenId);
            Assert.That(fighter.Id, Is.EqualTo(EnemyCatalog.FighterId));
            Assert.That(warden.Id, Is.EqualTo(EnemyCatalog.WardenId));
            Assert.That(EnemyCatalog.Default.ContainsEnemy(EnemyCatalog.WardenId), Is.False, "a boss is not an enemy kind");
            Assert.That(EnemyCatalog.Default.ContainsBoss(EnemyCatalog.FighterId), Is.False, "an enemy kind is not a boss");

            Assert.That(StageCatalog.Default.Find(StageCatalog.OpeningId).PathId, Is.EqualTo(PathCatalog.OpeningId));
        }

        [Test]
        public void EmptyCatalogsAreAllowed()
        {
            Assert.That(new PathCatalog(Array.Empty<RailPath>()).Paths, Is.Empty);
            Assert.That(new StageCatalog(Array.Empty<StageSpec>()).Stages, Is.Empty);
            var enemies = new EnemyCatalog(Array.Empty<EnemyKind>(), Array.Empty<BossKind>());
            Assert.That(enemies.Enemies, Is.Empty);
            Assert.That(enemies.Bosses, Is.Empty);
        }

        [Test]
        public void ABrokenListIsRefused()
        {
            var path = new RailPath("a", _points, _speeds);

            Assert.That(Assert.Throws<ArgumentNullException>(() => new PathCatalog(null)).ParamName, Is.EqualTo("paths"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => new StageCatalog(null)).ParamName, Is.EqualTo("stages"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => new EnemyCatalog(null, Array.Empty<BossKind>())).ParamName, Is.EqualTo("enemies"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => new EnemyCatalog(Array.Empty<EnemyKind>(), null)).ParamName, Is.EqualTo("bosses"));
            Assert.Throws<ArgumentException>(() => new PathCatalog(new[] { path, path }));
            Assert.Throws<ArgumentException>(() => new PathCatalog(_nullPath));
        }

        [Test]
        public void AnUnknownIdIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PathCatalog.Default.Find("missing"));
            Assert.Throws<ArgumentOutOfRangeException>(() => StageCatalog.Default.Find("missing"));
            Assert.Throws<ArgumentOutOfRangeException>(() => EnemyCatalog.Default.FindEnemy(EnemyCatalog.WardenId));
            Assert.Throws<ArgumentOutOfRangeException>(() => EnemyCatalog.Default.FindBoss(EnemyCatalog.FighterId));
            Assert.Throws<ArgumentNullException>(() => EnemyCatalog.Default.FindEnemy(null));
        }
    }
}
