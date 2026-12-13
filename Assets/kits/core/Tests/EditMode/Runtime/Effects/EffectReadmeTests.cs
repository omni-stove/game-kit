using System;
using System.IO;
using System.Reflection;
using GameKit.Runtime.Surfaces;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    // README のエフェクトを差し替える手順が名指しするメニュー・コンポーネント・欄と、案内する Effekseer の kit が実在するかだけを見る。
    public sealed class EffectReadmeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string EffekseerPackage = "com.omnistove.game-kit.effekseer";

        [Test]
        public void TheStepsNameTheCreateMenus()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");

            foreach (var type in new[] { typeof(PrefabEffectAsset), typeof(SurfaceImpactCatalog) })
            {
                var menu = type.GetCustomAttribute<CreateAssetMenuAttribute>();
                Assert.That(menu, Is.Not.Null, type.Name);
                Assert.That(readme, Does.Contain("`Assets > Create > " + menu.menuName.Replace("/", " > ") + "`"), type.Name);
            }
        }

        [Test]
        public void TheStepsNameFieldsThatExist()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");

            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(nameof(AircraftEffects)) + "`"));
            AssertField(readme, typeof(PrefabEffectAsset), "_prefab");
            AssertField(readme, typeof(PrefabEffectAsset), "_maxLifetime");
            AssertField(readme, typeof(SurfaceImpactCatalog), "_surfaces");
            AssertField(readme, typeof(SurfaceImpactAssets), "_effectAsset");
            AssertField(readme, typeof(AircraftEffects), "_vaporEffect");
            Assert.That(typeof(SurfaceImpactAssets).GetField("_effectAsset", Fields).FieldType, Is.EqualTo(typeof(EffectAsset)));
            Assert.That(typeof(AircraftEffects).GetField("_vaporEffect", Fields).FieldType, Is.EqualTo(typeof(EffectAsset)));
        }

        [Test]
        public void TheEffekseerStepPointsAtAKitThatExists()
        {
            var readme = ReadRepoFile("Assets", "kits", "core", "README.md");
            var package = ReadRepoFile("Assets", "kits", "effekseer", "package.json");

            Assert.That(readme, Does.Contain("`" + EffekseerPackage + "`"));
            Assert.That(package, Does.Contain("\"name\": \"" + EffekseerPackage + "\""));
            Assert.That(ReadRepoFile("Assets", "kits", "effekseer", "README.md"), Does.Contain("Effekseer Effect"));
        }

        private static void AssertField(string readme, Type type, string field)
        {
            Assert.That(type.GetField(field, Fields), Is.Not.Null, type.Name + "." + field);
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(field) + "`"), field);
        }

        private static string ReadRepoFile(params string[] parts)
        {
            var relative = Path.Combine(parts);
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, relative);
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore($"{string.Join("/", parts)} exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
