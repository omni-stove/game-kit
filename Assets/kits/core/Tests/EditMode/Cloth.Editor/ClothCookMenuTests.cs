using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothCookMenuTests
    {
        [Test]
        public void ClothSettingsHaveACookItemInTheirContextMenu()
        {
            var method = typeof(ClothCookMenu).GetMethod("CookFromMenu", BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(method, Is.Not.Null);
            Assert.That(method.GetCustomAttribute<MenuItem>().menuItem, Is.EqualTo("CONTEXT/ClothSetting/Cook"));
        }

        [Test]
        public void CookingFromTheMenuFillsTheCookedData()
        {
            var mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.down, new Vector3(1f, -1f, 0f) },
                triangles = new[] { 0, 1, 3, 0, 3, 2 },
                boneWeights = new[]
                {
                    new BoneWeight { weight0 = 1f },
                    new BoneWeight { weight0 = 1f },
                    new BoneWeight { weight0 = 1f },
                    new BoneWeight { weight0 = 1f },
                },
            };
            var setting = ScriptableObject.CreateInstance<ClothSetting>();
            try
            {
                setting.Mesh = mesh;
                setting.SetParts(new[] { new ClothPart("quad") });

                ClothCookMenu.Cook(setting);

                var cooked = setting.FindCooked("quad");
                Assert.That(cooked.ParticleCount, Is.EqualTo(4));
                Assert.That(cooked.StretchConstraints.Count, Is.EqualTo(5));
                Assert.That(cooked.BendConstraints.Count, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(setting);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
