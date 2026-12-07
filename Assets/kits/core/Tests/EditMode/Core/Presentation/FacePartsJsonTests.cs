using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FacePartsJsonTests
    {
        private const string _source = "face-parts.json";

        private static readonly string[] _expectedItemNames = { "cellHysteresis", "parts" };
        private static readonly string[] _expectedPartItemNames = { "id", "mirror", "yaw", "pitch", "cells" };
        private static readonly string[] _expectedKeyItemNames = { "angle", "x", "y" };
        private static readonly string[] _expectedCellItemNames = { "from", "cell" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = FacePartsJson.Parse(
                "{\"cellHysteresis\": 2.5, \"parts\": [{\"id\": \" mouth \", \"mirror\": true,"
                + " \"yaw\": [{\"angle\": 90, \"x\": 0.1, \"y\": 0.02}, {\"angle\": 0}],"
                + " \"pitch\": [{\"angle\": -45, \"y\": -0.03}],"
                + " \"cells\": [{\"from\": 0, \"cell\": 0}, {\"from\": 75, \"cell\": 2}]},"
                + " {\"id\": \"brows\"}]}",
                _source);

            Assert.That(spec.CellHysteresis, Is.EqualTo(2.5f));
            Assert.That(spec.Parts.Count, Is.EqualTo(2));

            var mouth = spec.Find("mouth");
            Assert.That(mouth, Is.SameAs(spec.Parts[0]));
            Assert.That(mouth.Mirror, Is.True);
            Assert.That(mouth.Yaw.Count, Is.EqualTo(2));
            Assert.That(mouth.Yaw[0].Angle, Is.EqualTo(0f));
            Assert.That(mouth.Yaw[0].X, Is.EqualTo(0f));
            Assert.That(mouth.Yaw[1].Angle, Is.EqualTo(90f));
            Assert.That(mouth.Yaw[1].X, Is.EqualTo(0.1f));
            Assert.That(mouth.Yaw[1].Y, Is.EqualTo(0.02f));
            Assert.That(mouth.Pitch[0].Angle, Is.EqualTo(-45f));
            Assert.That(mouth.Pitch[0].X, Is.EqualTo(0f));
            Assert.That(mouth.Pitch[0].Y, Is.EqualTo(-0.03f));
            Assert.That(mouth.Cells.Count, Is.EqualTo(2));
            Assert.That(mouth.Cells[1].From, Is.EqualTo(75f));
            Assert.That(mouth.Cells[1].Cell, Is.EqualTo(2));

            var brows = spec.Find("brows");
            Assert.That(brows.Mirror, Is.False);
            Assert.That(brows.Yaw, Is.Empty);
            Assert.That(brows.Pitch, Is.Empty);
            Assert.That(brows.Cells, Is.Empty);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = FacePartsJson.Parse("{}", _source);

            Assert.That(empty.CellHysteresis, Is.EqualTo(4f));
            Assert.That(empty.Parts.Count, Is.EqualTo(3));
            Assert.That(empty.Find("mouth").Cells[1].From, Is.EqualTo(70f));
            Assert.That(FacePartsJson.Parse("{\"parts\": []}", _source).Parts, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(FacePartsJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(FacePartsJson.PartItemNames, Is.EqualTo(_expectedPartItemNames));
            Assert.That(FacePartsJson.KeyItemNames, Is.EqualTo(_expectedKeyItemNames));
            Assert.That(FacePartsJson.CellItemNames, Is.EqualTo(_expectedCellItemNames));
            Assert.That(FacePartsJson.ResourcePath, Is.EqualTo("Tuning/face-parts"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"cellHysteresis\": -1}").Item, Is.EqualTo("cellHysteresis"));
            Assert.That(Reject("{\"parts\": [{\"mirror\": true}]}").Item, Is.EqualTo("parts[0].id"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\"}, {\"id\": \"a\"}]}").Item, Is.EqualTo("parts"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"yaw\": [{\"x\": 1}]}]}").Item, Is.EqualTo("parts[0].yaw[0].angle"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"yaw\": [{\"angle\": 200}]}]}").Item, Is.EqualTo("parts[0].yaw[0].angle"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"mirror\": true, \"yaw\": [{\"angle\": -10}]}]}").Item, Is.EqualTo("parts[0].yaw"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"pitch\": [{\"angle\": 95}]}]}").Item, Is.EqualTo("parts[0].pitch"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"yaw\": [{\"angle\": 5}, {\"angle\": 5}]}]}").Item, Is.EqualTo("parts[0].yaw"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"cells\": [{\"from\": 0}]}]}").Item, Is.EqualTo("parts[0].cells[0].cell"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"cells\": [{\"from\": 0, \"cell\": -1}]}]}").Item, Is.EqualTo("parts[0].cells[0].cell"));
            Assert.That(Reject("{\"parts\": [{\"id\": \"a\", \"offset\": 1}]}").Item, Is.EqualTo("parts[0].offset"));
            Assert.That(Reject("{\"part\": []}").Item, Is.EqualTo("part"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => FacePartsJson.Parse("{\"parts\": [", _source));
            Assert.Throws<TuningJsonException>(() => FacePartsJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => FacePartsJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string text)
        {
            return Assert.Throws<TuningJsonException>(() => FacePartsJson.Parse(text, _source));
        }
    }
}
