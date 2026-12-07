using System;
using NUnit.Framework;

namespace GameKit.Editor.Tests
{
    public sealed class ScenePathArgumentTests
    {
        private const string Argument = "-gameScenePath";
        private const string DefaultPath = "Assets/Game/Scenes/Game.unity";

        [Test]
        public void ReturnsTheDefaultWithoutTheArgument()
        {
            Assert.That(
                ScenePathArgument.Resolve(new[] { "Unity", "-batchmode", "-executeMethod", "Game.Editor.SceneBuilder.Build" }, Argument, DefaultPath),
                Is.EqualTo(DefaultPath));
            Assert.That(ScenePathArgument.Resolve(null, Argument, DefaultPath), Is.EqualTo(DefaultPath));
            Assert.That(ScenePathArgument.Resolve(new string[0], Argument, null), Is.Null, "the default is the caller's to check");
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", Argument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(ScenePathArgument.Resolve(args, Argument, DefaultPath), Is.EqualTo("Assets/Scenes/Other.unity"));
            Assert.That(ScenePathArgument.Resolve(args, Argument, null), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        [Test]
        public void ReadsOnlyItsOwnArgument()
        {
            var args = new[] { "Unity", "-otherScenePath", @"Assets\Game\Game.unity", Argument, "Assets/Kit.unity" };

            Assert.That(ScenePathArgument.Resolve(args, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Game/Game.unity"));
            Assert.That(ScenePathArgument.Resolve(new[] { "Unity" }, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
            Assert.That(ScenePathArgument.Resolve(null, "-otherScenePath", "Assets/Default.unity"), Is.EqualTo("Assets/Default.unity"));
            Assert.Throws<ArgumentException>(() => ScenePathArgument.Resolve(new[] { "-otherScenePath", "Other.unity" }, "-otherScenePath", "Assets/Default.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { Argument } },
            new object[] { new[] { Argument, "-quit" } },
            new object[] { new[] { Argument, " " } },
            new object[] { new[] { Argument, "Assets/A.unity", Argument, "Assets/B.unity" } },
            new object[] { new[] { Argument, "Game.unity" } },
            new object[] { new[] { Argument, "Assets/../Game.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => ScenePathArgument.Resolve(args, Argument, DefaultPath));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("gameScenePath")]
        public void RefusesABadArgumentName(string argument)
        {
            Assert.Throws<ArgumentException>(() => ScenePathArgument.Resolve(new[] { "Unity" }, argument, DefaultPath));
            Assert.Throws<ArgumentException>(() => ScenePathArgument.Resolve(null, argument, DefaultPath));
        }

        [TestCase("")]
        [TestCase("Game.unity")]
        [TestCase("/Assets/Game.unity")]
        [TestCase("Assets/Game.prefab")]
        [TestCase("Assets/../Game.unity")]
        [TestCase("Assets/./Game.unity")]
        [TestCase("Assets//Game.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            Assert.Throws<ArgumentException>(() => ScenePathArgument.Validate(path));
        }

        [Test]
        public void AcceptsASceneUnderAssets()
        {
            Assert.DoesNotThrow(() => ScenePathArgument.Validate("Assets/Game/Scenes/Game.unity"));
        }
    }
}
