using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class OrbitJsonTests
    {
        private const string _source = "camera.json";

        [Test]
        public void WrittenItemsReplaceTheDefaults()
        {
            var spec = OrbitJson.Parse("{ \"distance\": 9, \"maxPitch\": 45, \"invertPitch\": true }", _source);

            Assert.That(spec.Distance, Is.EqualTo(9f));
            Assert.That(spec.MaxPitch, Is.EqualTo(45f));
            Assert.That(spec.InvertPitch, Is.True);
            Assert.That(spec.MinPitch, Is.EqualTo(OrbitSpec.DefaultMinPitch), "an item left out keeps its default");
        }

        [TestCase("{ \"minDistance\": 7 }", OrbitJson.MinDistanceItem)]
        [TestCase("{ \"minPitch\": 30, \"maxPitch\": 10 }", OrbitJson.MaxPitchItem)]
        [TestCase("{ \"startPitch\": 80 }", OrbitJson.StartPitchItem)]
        [TestCase("{ \"maxPitch\": 90 }", OrbitJson.MaxPitchItem)]
        [TestCase("{ \"distance\": 0 }", OrbitJson.DistanceItem)]
        public void AnItemOutOfRangeIsRejectedByName(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => OrbitJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void ReadFallsBackToTheDefaultsAndSaysWhy()
        {
            var problems = new List<string>();

            Assert.That(OrbitJson.Read(new ContentSource(null, "Resources/Action3D/camera.json"), problems), Is.SameAs(OrbitSpec.Default));
            Assert.That(OrbitJson.Read(new ContentSource("{ not json", _source), problems), Is.SameAs(OrbitSpec.Default));
            Assert.That(OrbitJson.Read(new ContentSource("{ \"distance\": 4 }", _source), problems).Distance, Is.EqualTo(4f));

            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Is.EqualTo("[Action3D] no 'Resources/Action3D/camera.json' was found; using the built-in defaults"));
            Assert.That(problems[1], Does.StartWith(Log.Tag).And.EndWith("; using the built-in defaults"));
        }

        // camera.json はコードの既定値の写しとして置く。ずれると「JSON を消したらカメラが変わる」ことになる。
        [Test]
        public void TheShippedCameraMatchesTheDefaults()
        {
            var path = PathOf(_source);
            var spec = OrbitJson.Parse(File.ReadAllText(path), _source);
            var expected = OrbitSpec.Default;

            Assert.That(spec.Distance, Is.EqualTo(expected.Distance));
            Assert.That(spec.MinDistance, Is.EqualTo(expected.MinDistance));
            Assert.That(spec.FocusHeight, Is.EqualTo(expected.FocusHeight));
            Assert.That(spec.StartPitch, Is.EqualTo(expected.StartPitch));
            Assert.That(spec.MinPitch, Is.EqualTo(expected.MinPitch));
            Assert.That(spec.MaxPitch, Is.EqualTo(expected.MaxPitch));
            Assert.That(spec.StickDegreesPerSecond, Is.EqualTo(expected.StickDegreesPerSecond));
            Assert.That(spec.PointerDegreesPerUnit, Is.EqualTo(expected.PointerDegreesPerUnit));
            Assert.That(spec.InvertPitch, Is.EqualTo(expected.InvertPitch));
            Assert.That(spec.WallMargin, Is.EqualTo(expected.WallMargin));
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "action3d", "Resources", "Action3D", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/action3d exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
