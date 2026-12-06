using System;
using NUnit.Framework;
using Rpg.Runtime;

namespace Rpg.Tests
{
    public sealed class ScreenControlsTests
    {
        [Test]
        public void TheShippedInputHasEveryAction()
        {
            var input = ScreenResources.LoadInput();
            Assert.That(input, Is.Not.Null, "Resources/" + ScreenResources.InputPath + ".json");

            using (var controls = ScreenControls.Load(input.text))
            {
                foreach (var name in ScreenControls.ActionNames)
                {
                    Assert.That(controls.Find(name), Is.Not.Null, name);
                }

                Assert.That(controls.Read(), Is.Null, "nothing is pressed");
            }
        }

        [Test]
        public void InputWithoutTheMapIsRefused()
        {
            const string json = "{ \"name\": \"Other\", \"maps\": [{ \"name\": \"Other\", \"actions\": [], \"bindings\": [] }] }";

            Assert.Throws<ArgumentException>(() => ScreenControls.Load(json));
        }

        [Test]
        public void BrokenInputIsAFormatProblem()
        {
            Assert.Throws<FormatException>(() => ScreenControls.Load("{ not json"));
            Assert.Throws<ArgumentNullException>(() => ScreenControls.Load(null));
        }
    }
}
