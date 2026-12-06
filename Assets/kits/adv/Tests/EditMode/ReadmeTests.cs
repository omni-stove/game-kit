using System.IO;
using Adv.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Adv.Tests
{
    // README の手順が名指す型・欄・キーが実在するかだけを見る。
    public sealed class ReadmeTests
    {
        [Test]
        public void TheScreenStepsNameThePartsTheBootstrapTakes()
        {
            var readme = Read();

            Assert.That(readme, Does.Contain("`Bootstrap.StageTypes`"));
            Assert.That(Bootstrap.StageTypes, Is.Not.Null);
            foreach (var part in new[] { typeof(InvestigationView), typeof(ConfrontationView), typeof(MenuView) })
            {
                Assert.That(readme, Does.Contain("`" + part.Name + "`"));
                Assert.That(part.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(part), Is.True, part.Name);
            }

            Assert.That(readme, Does.Contain("`Bootstrap.Use(TextLookup)`"));
            Assert.That(typeof(Bootstrap).GetMethod(nameof(Bootstrap.Use), new[] { typeof(GameKit.Core.TextLookup) }), Is.Not.Null);
            Assert.That(typeof(Bootstrap).GetProperty(nameof(Bootstrap.Keys)), Is.Not.Null, "the Keys field");
        }

        [Test]
        public void ThePlayerStepsNameTheBoundKeys()
        {
            var readme = Read();
            var input = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text;

            foreach (var (named, path) in new[]
            {
                ("Tab", "<Keyboard>/tab"),
                ("E ", "<Keyboard>/e"),
                ("X ", "<Keyboard>/x"),
                ("Enter", "<Keyboard>/enter"),
                ("Esc", "<Keyboard>/escape"),
                ("← →", "<Keyboard>/leftArrow"),
                ("← →", "<Keyboard>/rightArrow"),
            })
            {
                Assert.That(readme, Does.Contain(named), named);
                Assert.That(input, Does.Contain("\"path\": \"" + path + "\""), path);
            }
        }

        private static string Read()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "adv", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/adv exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
