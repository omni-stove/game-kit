using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace GameKit.Runtime.Tests
{
    // README の壊れる建物を置く手順が名指しする部品・Inspector の欄・ログの印が、コードに実在するかだけを見る。
    public sealed class DestructionReadmeTests
    {
        [TestCase(typeof(DestructibleStructure))]
        [TestCase(typeof(DestructiblePiece))]
        [TestCase(typeof(DebrisPool))]
        public void TheStepsNameTheComponentsAsAddComponentShowsThem(Type component)
        {
            Assert.That(ReadReadme(), Does.Contain("`" + ObjectNames.NicifyVariableName(component.Name) + "`"));
        }

        [TestCase(typeof(DestructibleStructure), "_destructionEnabled")]
        [TestCase(typeof(DestructibleStructure), "_debrisPool")]
        [TestCase(typeof(DestructiblePiece), "_index")]
        [TestCase(typeof(DestructiblePiece), "_grounded")]
        [TestCase(typeof(DestructiblePiece), "_maxHealth")]
        [TestCase(typeof(DebrisPool), "_debrisPrefab")]
        [TestCase(typeof(DebrisPool), "_capacity")]
        [TestCase(typeof(DebrisPool), "_lifetime")]
        [TestCase(typeof(DebrisPool), "_density")]
        [TestCase(typeof(DebrisPool), "_minMass")]
        [TestCase(typeof(DestructibleStructure), "_minFragmentSize")]
        [TestCase(typeof(DestructibleStructure), "_maxFragmentSize")]
        [TestCase(typeof(DestructibleStructure), "_fragmentSizeRatio")]
        [TestCase(typeof(DestructibleStructure), "_fragmentUpwardBias")]
        public void TheStepsNameInspectorFieldsThatExist(Type component, string field)
        {
            Assert.That(component.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null, field);
            Assert.That(ReadReadme(), Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"));
        }

        [Test]
        public void TheStepsNameTheLogTag()
        {
            Assert.That(ReadReadme(), Does.Contain("`" + DestructibleStructure.LogTag + "`"));
        }

        private static string ReadReadme()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "core", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/core/README.md exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
