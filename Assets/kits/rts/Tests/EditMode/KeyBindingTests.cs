using GameKit.Runtime;
using NUnit.Framework;
using Rts.Runtime;
using UnityEngine;

namespace Rts.Tests
{
    public sealed class KeyBindingTests
    {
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
        [TestCase("<Gamepad>/start", Controls.PauseAction)]
        [TestCase("<Gamepad>/leftStick", Controls.PanAction)]
        [TestCase("<Gamepad>/buttonSouth", Controls.AttackMoveAction)]
        [TestCase("<Gamepad>/buttonWest", Controls.StopAction)]
        [TestCase("<Gamepad>/buttonNorth", Controls.HoldAction)]
        [TestCase("<Gamepad>/leftShoulder", Controls.BuildAction)]
        [TestCase("<Gamepad>/rightShoulder", Controls.TrainAction)]
        [TestCase("<Gamepad>/buttonEast", Controls.CancelAction)]
        public void TheKeysAreBound(string path, string action)
        {
            var json = Resources.Load<TextAsset>(KitDataPaths.PathIn(ResourcePaths.Folder, ResourcePaths.InputActionsFile));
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

        // Esc を Pause にも割り当てると、KitHost が配置の取り消しより先にポーズを開くので、Esc は Cancel にだけ置く。
        [Test]
        public void EscapeIsNotBoundToPause()
        {
            var json = Resources.Load<TextAsset>(KitDataPaths.PathIn(ResourcePaths.Folder, ResourcePaths.InputActionsFile));
            var controls = Controls.Load(json.text);
            try
            {
                Assert.That(controls.Pause, Is.Not.Null);
                foreach (var binding in controls.Pause.bindings)
                {
                    Assert.That(binding.path, Is.Not.EqualTo("<Keyboard>/escape"));
                }
            }
            finally
            {
                controls.Dispose();
            }
        }
    }
}
