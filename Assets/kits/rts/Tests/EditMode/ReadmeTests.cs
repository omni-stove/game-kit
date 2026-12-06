using System.IO;
using NUnit.Framework;
using Rts.Runtime;
using UnityEngine;

namespace Rts.Tests
{
    // README の手順が名指す部品とキーが実在するかだけを見る。
    public sealed class ReadmeTests
    {
        [Test]
        public void ThePlayStepsNameTheBootstrap()
        {
            Assert.That(Read(), Does.Contain("`" + typeof(Bootstrap).FullName + "`"));
        }

        [TestCase("<Keyboard>/a", Controls.AttackMoveAction)]
        [TestCase("<Keyboard>/p", Controls.PatrolAction)]
        [TestCase("<Keyboard>/h", Controls.HoldAction)]
        [TestCase("<Keyboard>/s", Controls.StopAction)]
        [TestCase("<Keyboard>/b", Controls.BuildAction)]
        [TestCase("<Keyboard>/t", Controls.TrainAction)]
        [TestCase("<Keyboard>/escape", Controls.CancelAction)]
        [TestCase("<Keyboard>/q", Controls.RotateAction)]
        [TestCase("<Keyboard>/e", Controls.RotateAction)]
        [TestCase("<Keyboard>/ctrl", Controls.GroupModifierAction)]
        [TestCase("<Keyboard>/shift", Controls.AdditiveAction)]
        public void TheKeysTheStepsNameAreBound(string path, string action)
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.PathIn(ResourcePaths.Folder, ResourcePaths.InputActionsFile));
            var controls = Controls.Load(json.text);
            try
            {
                var bound = false;
                foreach (var binding in controls.Actions.FindAction(Controls.MapName + "/" + action, true).bindings)
                {
                    bound |= binding.path == path;
                }

                Assert.That(bound, Is.True, path + " → " + action);
            }
            finally
            {
                controls.Dispose();
            }
        }

        private static string Read()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/rts exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
