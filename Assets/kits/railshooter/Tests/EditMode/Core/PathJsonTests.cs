using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class PathJsonTests
    {
        private static readonly Vector3[] _canyonPoints = { Vector3.Zero, new Vector3(0f, 5f, 50f), new Vector3(10f, 5f, 100f) };
        private static readonly float[] _canyonSpeeds = { 20f, 30f };

        [Test]
        public void APathIsReadAndFoundByItsId()
        {
            var catalog = Parse("{'paths':[{'id':'canyon','points':[[0,0,0],[0,5,50],[10,5,100]],'speeds':[20,30]}]}");

            var path = catalog.Find("canyon");

            Assert.That(catalog.Contains("canyon"), Is.True);
            Assert.That(path.Id, Is.EqualTo("canyon"));
            Assert.That(path.Points, Is.EqualTo(_canyonPoints));
            Assert.That(path.Speeds, Is.EqualTo(_canyonSpeeds));
        }

        [Test]
        public void WithoutPathsTheCatalogIsEmpty()
        {
            var catalog = Parse("{}");

            Assert.That(catalog.Paths, Is.Empty);
            Assert.That(catalog.Contains(PathCatalog.OpeningId), Is.False);
        }

        [Test]
        public void AnUnknownIdIsRefused()
        {
            var catalog = Parse("{'paths':[{'id':'canyon','points':[[0,0,0],[0,0,10]],'speeds':[5]}]}");

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find("Canyon")).ParamName, Is.EqualTo("id"));
            Assert.Throws<ArgumentNullException>(() => catalog.Find(null));
        }

        [TestCase("{'paths':[{'points':[[0,0,0],[0,0,1]],'speeds':[1]}]}", "paths[0].id")]
        [TestCase("{'paths':[{'id':'a','speeds':[1]}]}", "paths[0].points")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,0,1]]}]}", "paths[0].speeds")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,1]],'speeds':[1]}]}", "paths[0].points[1]")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,0,'far']],'speeds':[1]}]}", "paths[0].points[1][2]")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,0,1]],'speeds':[1,2]}]}", "paths[0].speeds")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,0,1]],'speeds':[0]}]}", "paths[0].speeds")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,0,0]],'speeds':[1]}]}", "paths[0].points")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0]],'speeds':[]}]}", "paths[0].points")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,0,1]],'speeds':[1],'loop':true}]}", "paths[0].loop")]
        [TestCase("{'paths':[{'id':'a','points':[[0,0,0],[0,0,1]],'speeds':[1]},{'id':'a','points':[[0,0,0],[0,0,1]],'speeds':[1]}]}", "paths[1].id")]
        [TestCase("{'path':[]}", "path")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("paths.json"));
        }

        [Test]
        public void TheRefusalsNameTheRepeatedIdAndTheBadPoint()
        {
            var repeated = Assert.Throws<TuningJsonException>(() => Parse(
                "{'paths':[{'id':'a','points':[[0,0,0],[0,0,1]],'speeds':[1]},{'id':'a','points':[[0,0,0],[0,0,1]],'speeds':[1]}]}"));
            var shortPoint = Assert.Throws<TuningJsonException>(() => Parse("{'paths':[{'id':'a','points':[[0,0,0],[0,1]],'speeds':[1]}]}"));

            Assert.That(repeated.Message, Does.Contain("id 'a' is used by more than one path"));
            Assert.That(shortPoint.Message, Does.Contain("must be an array of 3 numbers (x, y, z)"));
        }

        private static PathCatalog Parse(string json)
        {
            return PathJson.Parse(json.Replace('\'', '"'), "paths.json");
        }
    }
}
