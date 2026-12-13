using System.Linq;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class MovementJsonTests
    {
        private const string _source = "Rts/movement";

        private static readonly Vector2[] _lineOfThree = { new Vector2(-1f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
        private static readonly Vector2[] _columnOfThree = { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, -1f) };
        private static readonly Vector2[] _clusterOfFour = { new Vector2(-0.75f, 0.5f), new Vector2(0.25f, 0.5f), new Vector2(-0.25f, -0.5f), new Vector2(0.75f, -0.5f) };
        private static readonly Vector2[] _twoWideOfThree = { new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -0.5f) };

        [Test]
        public void TheMovementValuesAndFormationsAreReadFromTheData()
        {
            var movement = MovementJson.Parse(
                Json.Of("{ 'arriveDistance': 0.2, 'separationRadius': 0.8, 'maxFlowFields': 4, 'defaultFormationId': 'wedge', "
                    + "'formations': [ { 'id': 'wedge', 'nameKey': 'formation.wedge', 'shape': 'line', 'spacing': 1.5, 'width': 3 } ] }"),
                _source);

            Assert.That(movement.ArriveDistance, Is.EqualTo(0.2f));
            Assert.That(movement.SeparationRadius, Is.EqualTo(0.8f));
            Assert.That(movement.MaxFlowFields, Is.EqualTo(4));
            Assert.That(movement.DefaultFormation, Is.EqualTo("wedge"));
            var wedge = movement.Formations.Find("wedge");
            Assert.That(wedge.NameKey, Is.EqualTo("formation.wedge"));
            Assert.That(wedge.Shape, Is.EqualTo(FormationShape.Line));
            Assert.That(wedge.Spacing, Is.EqualTo(1.5f));
            Assert.That(wedge.Width, Is.EqualTo(3));
        }

        [Test]
        public void AnEmptyFileIsTheDefault()
        {
            var movement = MovementJson.Parse("{}", _source);

            Assert.That(movement.Formations, Is.SameAs(FormationSpec.Defaults));
            Assert.That(movement.DefaultFormation, Is.EqualTo(MovementSpec.DefaultFormationId));
            Assert.That(movement.StuckSeconds, Is.EqualTo(MovementSpec.DefaultStuckSeconds));
            Assert.That(movement.ProgressStep, Is.EqualTo(MovementSpec.DefaultProgressStep));
            Assert.That(movement.ApproachCells, Is.EqualTo(MovementSpec.DefaultApproachCells));
            Assert.That(movement.SlotSearchRadius, Is.EqualTo(MovementSpec.DefaultSlotSearchRadius));
            Assert.That(movement.DirectRange, Is.EqualTo(MovementSpec.DefaultDirectRange));
        }

        [Test]
        public void ThePathingValuesAreReadFromTheData()
        {
            var movement = MovementJson.Parse(Json.Of("{ 'progressStep': 0.05, 'approachCells': 5, 'slotSearchRadius': 0, 'directRange': 4.5 }"), _source);

            Assert.That(movement.ProgressStep, Is.EqualTo(0.05f));
            Assert.That(movement.ApproachCells, Is.EqualTo(5));
            Assert.That(movement.SlotSearchRadius, Is.EqualTo(0));
            Assert.That(movement.DirectRange, Is.EqualTo(4.5f));
        }

        [Test]
        public void TheShippedMovementMatchesTheDefaults()
        {
            var movement = MovementJson.Parse(VoiceField.ShippedText("movement.json"), _source);
            var expected = MovementSpec.Default;

            Assert.That(movement, Is.Not.SameAs(expected));
            Assert.That(movement.ProgressStep, Is.EqualTo(expected.ProgressStep));
            Assert.That(movement.ApproachCells, Is.EqualTo(expected.ApproachCells));
            Assert.That(movement.SlotSearchRadius, Is.EqualTo(expected.SlotSearchRadius));
            Assert.That(movement.MaxUnits, Is.EqualTo(expected.MaxUnits));
            Assert.That(movement.DirectRange, Is.EqualTo(expected.DirectRange));
            Assert.That(movement.MaxFlowFieldBuildsPerUpdate, Is.EqualTo(0));
            Assert.That(movement.MaxSightLooksPerUpdate, Is.EqualTo(0));
        }

        [Test]
        public void TheWorkLimitsPerTickAreReadFromTheData()
        {
            var movement = MovementJson.Parse(Json.Of("{ 'maxFlowFieldBuildsPerUpdate': 1, 'maxSightLooksPerUpdate': 20 }"), _source);

            Assert.That(movement.MaxFlowFieldBuildsPerUpdate, Is.EqualTo(1));
            Assert.That(movement.MaxSightLooksPerUpdate, Is.EqualTo(20));
            Assert.That(MovementJson.Parse("{}", _source).MaxFlowFieldBuildsPerUpdate, Is.EqualTo(MovementSpec.DefaultMaxFlowFieldBuildsPerUpdate));
            Assert.That(MovementJson.Parse("{}", _source).MaxSightLooksPerUpdate, Is.EqualTo(MovementSpec.DefaultMaxSightLooksPerUpdate));
        }

        [TestCase("{ 'formations': [ { 'id': 'cluster', 'shape': 'triangle' } ] }", "formations[0].shape")]
        [TestCase("{ 'formations': [ { 'id': 'cluster', 'spacing': 0 } ] }", "formations[0].spacing")]
        [TestCase("{ 'formations': [ { 'id': 'cluster', 'width': -1 } ] }", "formations[0].width")]
        [TestCase("{ 'formations': [ { 'id': 'line' } ] }", "defaultFormationId")]
        [TestCase("{ 'defaultFormationId': 'wedge' }", "defaultFormationId")]
        [TestCase("{ 'arriveDistance': 0 }", "arriveDistance")]
        [TestCase("{ 'giveUpSeconds': 1 }", "giveUpSeconds")]
        [TestCase("{ 'maxUnits': 0 }", "maxUnits")]
        [TestCase("{ 'progressStep': -0.1 }", "progressStep")]
        [TestCase("{ 'approachCells': 0 }", "approachCells")]
        [TestCase("{ 'slotSearchRadius': -1 }", "slotSearchRadius")]
        [TestCase("{ 'directRange': -1 }", "directRange")]
        [TestCase("{ 'maxFlowFieldBuildsPerUpdate': -1 }", "maxFlowFieldBuildsPerUpdate")]
        [TestCase("{ 'maxSightLooksPerUpdate': -1 }", "maxSightLooksPerUpdate")]
        [TestCase("{ 'speed': 1 }", "speed")]
        public void ABadValueIsRefusedAtItsItem(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => MovementJson.Parse(Json.Of(text), _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void EachShapeLaysOutItsPlacesAroundTheMiddle()
        {
            Assert.That(new FormationSpec("a", shape: FormationShape.Line).Layout(3), Is.EqualTo(_lineOfThree));
            Assert.That(new FormationSpec("b", shape: FormationShape.Column).Layout(3), Is.EqualTo(_columnOfThree));
            Assert.That(new FormationSpec("c", shape: FormationShape.Cluster).Layout(4), Is.EqualTo(_clusterOfFour));
            Assert.That(new FormationSpec("d", shape: FormationShape.Line, width: 2).Layout(3), Is.EqualTo(_twoWideOfThree));
            Assert.That(new FormationSpec("e").Layout(0), Is.Empty);
        }

        [Test]
        public void NoTwoPlacesOfTheDefaultFormationsAreCloserThanTheSpacing()
        {
            foreach (var formation in FormationSpec.Defaults.Items)
            {
                var places = formation.Layout(20);
                for (var i = 0; i < places.Count; i++)
                {
                    for (var j = i + 1; j < places.Count; j++)
                    {
                        Assert.That(Vector2.Distance(places[i], places[j]), Is.GreaterThanOrEqualTo(formation.Spacing - 1e-4f), formation.Id);
                    }
                }

                Assert.That(places.Select(place => place.X).Average(), Is.EqualTo(0f).Within(0.3f), formation.Id + " is centred across");
            }
        }
    }
}
