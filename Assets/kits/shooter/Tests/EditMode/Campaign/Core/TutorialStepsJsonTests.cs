using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Campaign.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TutorialStepsJsonTests
    {
        private const string _source = "tutorial.json";

        private static readonly string[] _expectedItemNames = { "moveMeters", "aimSeconds", "hitsRequired", "teleportMeters", "completedDisplaySeconds" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = TutorialStepsJson.Parse(
                "{\"moveMeters\": 5, \"aimSeconds\": 1.25, \"hitsRequired\": 7, \"teleportMeters\": 3.5, \"completedDisplaySeconds\": 2}",
                _source);

            Assert.That(spec.MoveMeters, Is.EqualTo(5f));
            Assert.That(spec.AimSeconds, Is.EqualTo(1.25f));
            Assert.That(spec.HitsRequired, Is.EqualTo(7));
            Assert.That(spec.TeleportMeters, Is.EqualTo(3.5f));
            Assert.That(spec.CompletedDisplaySeconds, Is.EqualTo(2f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = TutorialStepsJson.Parse("{}", _source);

            Assert.That(empty.MoveMeters, Is.EqualTo(3f));
            Assert.That(empty.AimSeconds, Is.EqualTo(0.5f));
            Assert.That(empty.HitsRequired, Is.EqualTo(3));
            Assert.That(empty.TeleportMeters, Is.EqualTo(2f));
            Assert.That(empty.CompletedDisplaySeconds, Is.EqualTo(4f));
            Assert.That(TutorialStepsJson.Parse("{\"hitsRequired\": 5}", _source).MoveMeters, Is.EqualTo(TutorialStepsSpec.DefaultMoveMeters));
        }

        [Test]
        public void TheDefaultsAreTheValuesBeforeTheFile()
        {
            var spec = TutorialStepsSpec.Default;

            Assert.That(spec.MoveMeters, Is.EqualTo(3f));
            Assert.That(spec.AimSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.HitsRequired, Is.EqualTo(3));
            Assert.That(spec.TeleportMeters, Is.EqualTo(2f));
            Assert.That(spec.CompletedDisplaySeconds, Is.EqualTo(4f));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(TutorialStepsJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(TutorialStepsJson.ResourcePath, Is.EqualTo("Tuning/tutorial"));
        }

        [Test]
        public void TheReadHitsAreWhatTheShootStepWaitsFor()
        {
            var steps = new TutorialSteps(TutorialStepsJson.Parse("{\"hitsRequired\": 5}", _source));

            Assert.That(steps.HitsRequired, Is.EqualTo(5));
            Assert.That(new TutorialStatus(steps, "Player/Move", InputDeviceKind.KeyboardMouse).HitsRequired, Is.EqualTo(5));
        }

        [TestCase("{\"moveMeters\": 0}", "moveMeters")]
        [TestCase("{\"aimSeconds\": -1}", "aimSeconds")]
        [TestCase("{\"hitsRequired\": 0}", "hitsRequired")]
        [TestCase("{\"teleportMeters\": -2}", "teleportMeters")]
        [TestCase("{\"completedDisplaySeconds\": -1}", "completedDisplaySeconds")]
        public void AnOutOfRangeValueNamesItsItem(string json, string item)
        {
            var rejected = Assert.Throws<TuningJsonException>(() => TutorialStepsJson.Parse(json, _source));

            Assert.That(rejected.SourceName, Is.EqualTo(_source));
            Assert.That(rejected.Item, Is.EqualTo(item));
            Assert.That(rejected.Message, Does.StartWith("tutorial JSON 'tutorial.json' item '" + item + "' is invalid: "));
            Assert.That(rejected.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void AnUnknownItemAWrongTypeOrBrokenJsonIsRejected()
        {
            var unknown = Assert.Throws<TuningJsonException>(() => TutorialStepsJson.Parse("{\"hits\": 2}", _source));
            var fraction = Assert.Throws<TuningJsonException>(() => TutorialStepsJson.Parse("{\"hitsRequired\": 2.5}", _source));
            var wrongType = Assert.Throws<TuningJsonException>(() => TutorialStepsJson.Parse("{\"moveMeters\": \"far\"}", _source));
            var notAnObject = Assert.Throws<TuningJsonException>(() => TutorialStepsJson.Parse("[]", _source));
            var broken = Assert.Throws<TuningJsonException>(() => TutorialStepsJson.Parse("{\"moveMeters\": ", _source));

            Assert.That(unknown.Item, Is.EqualTo("hits"));
            Assert.That(unknown.Message, Does.Contain("hitsRequired"), "lists the known items");
            Assert.That(fraction.Item, Is.EqualTo("hitsRequired"));
            Assert.That(wrongType.Item, Is.EqualTo("moveMeters"));
            Assert.That(notAnObject.Item, Is.Null);
            Assert.That(broken.Item, Is.Null);
            Assert.Throws<ArgumentNullException>(() => TutorialStepsJson.Parse(null, _source));
        }

        [Test]
        public void AnUnnamedSourceIsNamedByItsKind()
        {
            var rejected = Assert.Throws<TuningJsonException>(() => TutorialStepsJson.Parse("{\"hitsRequired\": 0}", null));

            Assert.That(rejected.Message, Does.StartWith("tutorial JSON '(unnamed tutorial JSON)' item 'hitsRequired' is invalid: "));
        }
    }
}
