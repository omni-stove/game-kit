using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private const string _paths = "{\"paths\":[{\"id\":\"canyon\",\"points\":[[0,0,0],[0,0,100]],\"speeds\":[25]}]}";

        private static readonly float[] _canyonSpeeds = { 25f };

        private static readonly string[] _missingProblems =
        {
            "[RailShooter] no 'RailShooter/tuning' was found; using the built-in defaults",
            "[RailShooter] no 'RailShooter/paths' was found; using the built-in defaults",
        };

        [Test]
        public void ReadableFilesAreUsedWithoutProblems()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(new Source("{\"lockOnLimit\":3}", "tuning.json"), new Source(_paths, "paths.json"), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.LockOnLimit, Is.EqualTo(3));
            Assert.That(content.NewGame("canyon").Runner.Path.Speeds, Is.EqualTo(_canyonSpeeds));
        }

        [Test]
        public void AMissingFileFallsBackToTheDefaultsAndSaysSo()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(new Source(null, "RailShooter/tuning"), new Source(null, "RailShooter/paths"), problems);

            Assert.That(content.Spec, Is.SameAs(Spec.Default));
            Assert.That(content.Paths, Is.SameAs(PathCatalog.Default));
            Assert.That(problems, Is.EqualTo(_missingProblems));
        }

        [Test]
        public void ABrokenFileFallsBackOnlyForThatFile()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(new Source("{\"lockOnLimit\":0}", "tuning.json"), new Source(_paths, "paths.json"), problems);

            Assert.That(content.Spec, Is.SameAs(Spec.Default));
            Assert.That(content.Paths.Contains("canyon"), Is.True);
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[RailShooter] ").And.Contain("lockOnLimit").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void AnUnknownPathIdIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Content.Default.NewGame("missing"));
        }
    }
}
