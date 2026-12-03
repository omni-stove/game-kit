using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    // README の「布の揺れ」の手順が名指しするメニュー・引数・欄が、コードに実在するかだけを見る。
    public sealed class ClothReadmeTests
    {
        [Test]
        public void TheCreateStepNamesTheMenuAndTheCommandLineThatExist()
        {
            var readme = Readme();

            Assert.That(readme, Does.Contain("`" + MenuText(ClothSettingMenu.GameObjectRoot).TrimEnd(' ', '>') + "`"));
            Assert.That(readme, Does.Contain("`" + ClothSettingMenu.SkirtItem + "`"));
            Assert.That(readme, Does.Contain("`" + ClothSettingMenu.HairItem + "`"));
            Assert.That(readme, Does.Contain("`" + ClothSettingMenu.JacketItem + "`"));
            Assert.That(readme, Does.Contain(MethodName(typeof(ClothSettingFactory), nameof(ClothSettingFactory.CreateFromCommandLine))));
            Assert.That(readme, Does.Contain(ClothCommandLine.TargetArgument + " "));
            Assert.That(readme, Does.Contain(ClothCommandLine.PresetArgument + " " + ClothPresetDefaults.SkirtId));
            Assert.That(readme, Does.Contain(ClothCommandLine.OutArgument + " "));
            Assert.That(readme, Does.Contain(ClothCommandLine.RendererArgument + " "));
        }

        [Test]
        public void TheEditorStepNamesTheTabsThatExist()
        {
            var readme = Readme();

            foreach (ClothSettingTab tab in Enum.GetValues(typeof(ClothSettingTab)))
            {
                Assert.That(readme, Does.Contain("`" + tab + "`"), tab.ToString());
            }
        }

        [Test]
        public void TheDeformerStepNamesTheSolverKindsThatExist()
        {
            var readme = Readme();

            foreach (ClothSolverKind kind in Enum.GetValues(typeof(ClothSolverKind)))
            {
                Assert.That(readme, Does.Contain("`" + kind + "`"), kind.ToString());
            }

            Assert.That(readme, Does.Contain("`" + ClothDeformer.DefaultSolverKind + "`"));
            Assert.That(readme, Does.Contain("`" + ClothDeformer.LogTag + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(ClothDeformer) + "." + nameof(ClothDeformer.ActiveSolverKind) + "`"));
            Assert.That(typeof(ClothDeformer).GetField("_solverKind", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null, "Solver Kind");
            Assert.That(typeof(ClothDeformer).GetField("_setting", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null, "Setting");
        }

        [Test]
        public void TheSelfCollisionStepsNameTheFieldsAndTheProfilerSampleThatExist()
        {
            var readme = Readme();

            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(ClothSettingWindow.SelfCollisionProperty) + "`"));
            Assert.That(readme, Does.Contain("`" + ObjectNames.NicifyVariableName(ClothSettingWindow.LightweightProperty) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(ClothDeformer) + "." + nameof(ClothDeformer.SolvesSelfCollision) + "`"));
            Assert.That(readme, Does.Contain("`" + ClothSelfCollisionGpu.ProfilerSampleName + "`"));
        }

        [Test]
        public void TheDemoStepNamesTheMenuAndTheCommandLineThatExist()
        {
            var readme = Readme();

            Assert.That(readme, Does.Contain("`" + MenuText(ClothDemoBuilder.MenuPath) + "`"));
            Assert.That(readme, Does.Contain(MethodName(typeof(ClothDemoBuilder), nameof(ClothDemoBuilder.Build))));
            Assert.That(readme, Does.Contain(ClothDemoBuilder.ScenePathArgument + " "));
            Assert.That(MenuItemOf(typeof(ClothDemoBuilder), nameof(ClothDemoBuilder.BuildFromMenu)), Is.EqualTo(ClothDemoBuilder.MenuPath));
        }

        private static string MethodName(Type type, string method)
        {
            Assert.That(type.GetMethod(method, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null), Is.Not.Null, method);
            return "-executeMethod " + type.FullName + "." + method;
        }

        private static string MenuText(string path)
        {
            // Hierarchy の右クリックでは先頭の GameObject/ が出ないので、その後ろだけを手順に書く。
            var shown = path.StartsWith("GameObject/", StringComparison.Ordinal) ? path.Substring("GameObject/".Length) : path;
            return shown.Replace("/", " > ");
        }

        private static string MenuItemOf(Type type, string method)
        {
            var info = type.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(info, Is.Not.Null, method);
            return info.GetCustomAttribute<MenuItem>()?.menuItem;
        }

        private static string Readme()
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
