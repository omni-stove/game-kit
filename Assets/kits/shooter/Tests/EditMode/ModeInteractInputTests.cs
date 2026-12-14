using System.Collections.Generic;
using System.Reflection;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Edit Mode では Start/OnEnable/OnDisable が走らず、プロジェクト全体の Input Actions も差し替えたくないので、
    // テストごとに作ったアクションを欄に入れて Unity のメッセージを直に呼ぶ。
    public sealed class ModeInteractInputTests
    {
        private readonly List<Object> _objects = new List<Object>();
        private InputAction _interact;

        [SetUp]
        public void SetUp()
        {
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _objects)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }

            _objects.Clear();
            _interact.Dispose();
        }

        [Test]
        public void TurningOffTheHordeInputLeavesTheSharedActionToTheExtractionInput()
        {
            var horde = Create<HordeInteractInput>();
            var extraction = Create<ExtractionInteractInput>();
            Use(horde, _interact);
            Use(extraction, _interact);
            Call(horde, "OnEnable");
            Call(extraction, "OnEnable");
            Assert.That(_interact.enabled, Is.True);

            Call(horde, "OnDisable");
            Assert.That(_interact.enabled, Is.True, "the input enabled first must not stop the other");

            Call(extraction, "OnDisable");
            Assert.That(_interact.enabled, Is.False);
            Assert.That(SharedActionUsers.CountUsers(_interact), Is.EqualTo(0));
        }

        [Test]
        public void TurningOffTheExtractionInputLeavesTheSharedActionToTheHordeInput()
        {
            var horde = Create<HordeInteractInput>();
            var extraction = Create<ExtractionInteractInput>();
            Use(extraction, _interact);
            Use(horde, _interact);
            Call(extraction, "OnEnable");
            Call(horde, "OnEnable");

            Call(extraction, "OnDisable");
            Assert.That(_interact.enabled, Is.True);

            Call(horde, "OnDisable");
            Assert.That(_interact.enabled, Is.False);
        }

        [Test]
        public void EnablingTwiceCountsTheInputOnce()
        {
            var horde = Create<HordeInteractInput>();
            Use(horde, _interact);
            Call(horde, "OnEnable");
            Call(horde, "OnEnable");
            Assert.That(SharedActionUsers.CountUsers(_interact), Is.EqualTo(1));

            Call(horde, "OnDisable");
            Assert.That(_interact.enabled, Is.False);
        }

        [Test]
        public void AnActionAlreadyEnabledElsewhereStaysEnabled()
        {
            _interact.Enable();
            var extraction = Create<ExtractionInteractInput>();
            Use(extraction, _interact);
            Call(extraction, "OnEnable");
            Call(extraction, "OnDisable");

            Assert.That(_interact.enabled, Is.True);
        }

        private T Create<T>()
            where T : MonoBehaviour
        {
            var go = new GameObject(typeof(T).Name);
            _objects.Add(go);
            return go.AddComponent<T>();
        }

        private static void Use(MonoBehaviour input, InputAction action)
        {
            input.GetType()
                .GetField("_interactAction", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(input, action);
        }

        private static void Call(MonoBehaviour input, string message)
        {
            input.GetType()
                .GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(input, null);
        }
    }
}
