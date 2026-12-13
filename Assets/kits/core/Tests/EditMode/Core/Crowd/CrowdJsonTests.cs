using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CrowdJsonTests
    {
        private const string _source = "crowd.json";

        private static readonly string[] _expectedItemNames =
        {
            "cellSize", "originX", "originZ", "columns", "rows", "maxFlowFields", "sightRadius", "eyeHeight",
            "neighborCellSize", "maxUnits", "separationRadius", "separationStrength", "maxNeighbors",
            "maxFlowFieldBuildsPerUpdate", "maxSightLooksPerUpdate",
        };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = CrowdJson.Parse(
                "{\"cellSize\": 2, \"originX\": -10, \"originZ\": -20, \"columns\": 30, \"rows\": 40, \"maxFlowFields\": 3," +
                " \"sightRadius\": 12, \"eyeHeight\": 2.5, \"neighborCellSize\": 4, \"maxUnits\": 500," +
                " \"separationRadius\": 1.5, \"separationStrength\": 3, \"maxNeighbors\": 6," +
                " \"maxFlowFieldBuildsPerUpdate\": 2, \"maxSightLooksPerUpdate\": 50}",
                _source);

            Assert.That(spec.CellSize, Is.EqualTo(2f));
            Assert.That(spec.OriginX, Is.EqualTo(-10f));
            Assert.That(spec.OriginZ, Is.EqualTo(-20f));
            Assert.That(spec.Columns, Is.EqualTo(30));
            Assert.That(spec.Rows, Is.EqualTo(40));
            Assert.That(spec.MaxFlowFields, Is.EqualTo(3));
            Assert.That(spec.SightRadius, Is.EqualTo(12f));
            Assert.That(spec.EyeHeight, Is.EqualTo(2.5f));
            Assert.That(spec.NeighborCellSize, Is.EqualTo(4f));
            Assert.That(spec.NeighborColumns, Is.EqualTo(15));
            Assert.That(spec.NeighborRows, Is.EqualTo(20));
            Assert.That(spec.MaxUnits, Is.EqualTo(500));
            Assert.That(spec.SeparationRadius, Is.EqualTo(1.5f));
            Assert.That(spec.SeparationStrength, Is.EqualTo(3f));
            Assert.That(spec.MaxNeighbors, Is.EqualTo(6));
            Assert.That(spec.MaxFlowFieldBuildsPerUpdate, Is.EqualTo(2));
            Assert.That(spec.MaxSightLooksPerUpdate, Is.EqualTo(50));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = CrowdJson.Parse("{}", _source);

            Assert.That(spec.CellSize, Is.EqualTo(CrowdSpec.DefaultCellSize));
            Assert.That(spec.OriginX, Is.EqualTo(CrowdSpec.DefaultOriginX));
            Assert.That(spec.OriginZ, Is.EqualTo(CrowdSpec.DefaultOriginZ));
            Assert.That(spec.Columns, Is.EqualTo(CrowdSpec.DefaultColumns));
            Assert.That(spec.Rows, Is.EqualTo(CrowdSpec.DefaultRows));
            Assert.That(spec.MaxFlowFields, Is.EqualTo(CrowdSpec.DefaultMaxFlowFields));
            Assert.That(spec.SightRadius, Is.EqualTo(CrowdSpec.DefaultSightRadius));
            Assert.That(spec.EyeHeight, Is.EqualTo(CrowdSpec.DefaultEyeHeight));
            Assert.That(spec.NeighborCellSize, Is.EqualTo(CrowdSpec.DefaultNeighborCellSize));
            Assert.That(spec.MaxUnits, Is.EqualTo(CrowdSpec.DefaultMaxUnits));
            Assert.That(spec.SeparationRadius, Is.EqualTo(CrowdSpec.DefaultSeparationRadius));
            Assert.That(spec.SeparationStrength, Is.EqualTo(CrowdSpec.DefaultSeparationStrength));
            Assert.That(spec.MaxFlowFieldBuildsPerUpdate, Is.EqualTo(0));
            Assert.That(spec.MaxSightLooksPerUpdate, Is.EqualTo(0));
            Assert.That(spec.MaxNeighbors, Is.EqualTo(CrowdSpec.DefaultMaxNeighbors));
        }

        [Test]
        public void TheNeighborGridCoversTheWholeMapRoundedUp()
        {
            var spec = new CrowdSpec(cellSize: 1f, columns: 5, rows: 1, neighborCellSize: 2f);

            Assert.That(spec.NeighborColumns, Is.EqualTo(3));
            Assert.That(spec.NeighborRows, Is.EqualTo(1));
        }

        [Test]
        public void TheReadSpecShapesTheGrid()
        {
            var spec = CrowdJson.Parse("{\"cellSize\": 2, \"originX\": -10, \"columns\": 10, \"rows\": 4}", _source);
            var grid = new CrowdGrid(spec);

            Assert.That(grid.TryCellOf(new System.Numerics.Vector3(-7f, 0f, 1f), out var column, out var row), Is.True);
            Assert.That(column, Is.EqualTo(1));
            Assert.That(row, Is.EqualTo(0));
            Assert.That(grid.TryCellOf(new System.Numerics.Vector3(10f, 0f, 1f), out _, out _), Is.False);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CrowdJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var zeroCell = Reject("{\"cellSize\": 0}");
            var tooManyCells = Reject("{\"columns\": 2048, \"rows\": 1024}");
            var tooFineNeighbors = Reject("{\"columns\": 1024, \"rows\": 1024, \"neighborCellSize\": 0.5}");
            var noUnits = Reject("{\"maxUnits\": 0}");
            var negativeSight = Reject("{\"sightRadius\": -1}");
            var notInt = Reject("{\"maxNeighbors\": 1.5}");
            var unknownItem = Reject("{\"cell\": 2}");

            Assert.That(zeroCell.Item, Is.EqualTo("cellSize"));
            Assert.That(zeroCell.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(tooManyCells.Item, Is.EqualTo("rows"));
            Assert.That(tooFineNeighbors.Item, Is.EqualTo("neighborCellSize"));
            Assert.That(noUnits.Item, Is.EqualTo("maxUnits"));
            Assert.That(negativeSight.Item, Is.EqualTo("sightRadius"));
            Assert.That(notInt.Item, Is.EqualTo("maxNeighbors"));
            Assert.That(unknownItem.Item, Is.EqualTo("cell"));
            Assert.That(unknownItem.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void TextThatIsNotAnObjectIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => CrowdJson.Parse("{", _source));
            Assert.Throws<TuningJsonException>(() => CrowdJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => CrowdJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CrowdJson.Parse(json, _source));
        }
    }
}
