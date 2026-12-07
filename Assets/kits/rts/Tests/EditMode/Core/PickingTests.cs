using System;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class PickingTests
    {
        private const float _radius = 0.4f;

        [Test]
        public void PointingAtAUnitPicksIt()
        {
            var match = Skirmish.NewMatch();

            Assert.That(Picking.At(match, FactionSpec.BlueId, new Vector2(4.6f, 2.5f), _radius), Is.EqualTo(Skirmish.BlueWorkerA));
        }

        [Test]
        public void TheNearestUnitWinsWhenTwoAreInReach()
        {
            var match = Skirmish.NewMatch();

            Assert.That(Picking.At(match, FactionSpec.BlueId, new Vector2(4.5f, 3.1f), _radius), Is.EqualTo(Skirmish.BlueWorkerB));
        }

        [Test]
        public void PointingInsideABuildingPicksIt()
        {
            var match = Skirmish.NewMatch();

            Assert.That(Picking.At(match, FactionSpec.BlueId, new Vector2(1.5f, 1.5f), _radius), Is.EqualTo(Skirmish.BlueBaseId));
        }

        [Test]
        public void AnEnemyInSightCanBePicked()
        {
            var match = Skirmish.NewMatch();

            Assert.That(Picking.At(match, FactionSpec.BlueId, new Vector2(8.5f, 4.5f), _radius), Is.EqualTo(Skirmish.RedSoldier));
        }

        [Test]
        public void ThingsBehindTheFogCannotBePicked()
        {
            var match = Skirmish.NewMatch();

            Assert.That(match.Battle.VisibilityAt(FactionSpec.BlueId, new Cell(14, 6)), Is.EqualTo(CrowdVisibility.Unseen));
            Assert.That(Picking.At(match, FactionSpec.BlueId, new Vector2(14.5f, 6.5f), _radius), Is.EqualTo(0));
            Assert.That(Picking.At(match, FactionSpec.BlueId, new Vector2(14.5f, 1.5f), _radius), Is.EqualTo(0));
        }

        [Test]
        public void AResourceSiteInSightCanBePicked()
        {
            var match = Skirmish.NewMatch();

            Assert.That(Picking.At(match, FactionSpec.BlueId, Skirmish.SiteCell.Center, _radius), Is.EqualTo(Skirmish.SiteId));
        }

        [Test]
        public void EmptyGroundPicksNothing()
        {
            var match = Skirmish.NewMatch();

            Assert.That(Picking.At(match, FactionSpec.BlueId, new Vector2(10.5f, 1.5f), _radius), Is.EqualTo(0));
        }

        [Test]
        public void ANegativeRadiusIsRefused()
        {
            var match = Skirmish.NewMatch();

            Assert.Throws<ArgumentOutOfRangeException>(() => Picking.At(match, FactionSpec.BlueId, Vector2.Zero, -1f));
        }
    }
}
