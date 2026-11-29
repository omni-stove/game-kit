using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;

namespace Tactics.Tests
{
    // 待ちと間隔は 2 進で割り切れる値にし、足し引きの丸めで 1 フレームずれないようにする。
    public sealed class TacticsCursorRepeatTests
    {
        private const float Delay = 0.75f;
        private const float Interval = 0.5f;

        private static readonly Vector2 Left = new Vector2(-1f, 0f);
        private static readonly Vector2 Down = new Vector2(0f, -1f);

        [Test]
        public void TheTimingIsReadFromTheRulesNotTheDefaults()
        {
            var rules = Rules();
            Assert.That(rules.CursorRepeatDelaySeconds, Is.Not.EqualTo(TacticsRulesSpec.DefaultCursorRepeatDelaySeconds));
            Assert.That(rules.CursorRepeatIntervalSeconds, Is.Not.EqualTo(TacticsRulesSpec.DefaultCursorRepeatIntervalSeconds));

            var repeat = new TacticsCursorRepeat(rules);

            Assert.That(repeat.DelaySeconds, Is.EqualTo(Delay));
            Assert.That(repeat.IntervalSeconds, Is.EqualTo(Interval));
        }

        [Test]
        public void TheFirstRepeatWaitsTheDelayFromTheRules()
        {
            var repeat = new TacticsCursorRepeat(Rules());

            Assert.That(repeat.Step(Left, 0f), Is.EqualTo(TacticsCommand.Move(-1, 0)), "the first tilt moves at once");
            Assert.That(repeat.IsHeld, Is.True);
            Assert.That(repeat.Step(Left, TacticsRulesSpec.DefaultCursorRepeatDelaySeconds), Is.Null, "the default delay has passed, but not the configured one");
            Assert.That(repeat.Step(Left, 0.25f), Is.Null, "0.6 s held");
            Assert.That(repeat.Step(Left, 0.25f), Is.EqualTo(TacticsCommand.Move(-1, 0)), "0.85 s held: past the configured delay");
        }

        [Test]
        public void LaterRepeatsComeEveryIntervalFromTheRules()
        {
            var repeat = new TacticsCursorRepeat(Rules());
            repeat.Step(Down, 0f);
            Assert.That(repeat.Step(Down, Delay), Is.EqualTo(TacticsCommand.Move(0, 1)));

            Assert.That(repeat.Step(Down, 0.25f), Is.Null, "a quarter second is more than the default interval but less than the configured one");
            Assert.That(repeat.Step(Down, 0.125f), Is.Null);
            Assert.That(repeat.Step(Down, 0.125f), Is.EqualTo(TacticsCommand.Move(0, 1)), "half a second after the last repeat");
            Assert.That(repeat.Step(Down, Interval), Is.EqualTo(TacticsCommand.Move(0, 1)), "and again one interval later");
        }

        [Test]
        public void TheTimingWrittenInRulesJsonReachesTheRepeat()
        {
            var rules = TacticsRulesJson.Parse(
                "{ \"" + TacticsRulesJson.CursorRepeatDelaySecondsItem + "\": 0.75, \"" + TacticsRulesJson.CursorRepeatIntervalSecondsItem + "\": 0.5 }",
                "rules.json");

            var repeat = new TacticsCursorRepeat(rules);
            repeat.Step(Left, 0f);

            Assert.That(repeat.DelaySeconds, Is.EqualTo(Delay));
            Assert.That(repeat.IntervalSeconds, Is.EqualTo(Interval));
            Assert.That(repeat.Step(Left, 0.5f), Is.Null);
            Assert.That(repeat.Step(Left, 0.25f).HasValue, Is.True);
            Assert.That(repeat.Step(Left, 0.25f), Is.Null);
            Assert.That(repeat.Step(Left, 0.25f).HasValue, Is.True);
        }

        [Test]
        public void TheControlsBuildTheirRepeatFromTheRulesTheyAreGiven()
        {
            var input = Resources.Load<TextAsset>(TacticsResources.InputActionsPath);
            Assert.That(input, Is.Not.Null, "Resources/" + TacticsResources.InputActionsPath + ".json");

            using (var controls = TacticsControls.Load(input.text, Rules()))
            {
                Assert.That(controls.Repeat.DelaySeconds, Is.EqualTo(Delay));
                Assert.That(controls.Repeat.IntervalSeconds, Is.EqualTo(Interval));
            }
        }

        [Test]
        public void ResetForgetsTheHeldDirection()
        {
            var repeat = new TacticsCursorRepeat(Rules());
            repeat.Step(Left, 0f);
            repeat.Step(Left, 0.5f);

            repeat.Reset();

            Assert.That(repeat.IsHeld, Is.False);
            Assert.That(repeat.Step(Left, 0f), Is.EqualTo(TacticsCommand.Move(-1, 0)), "the same tilt after Reset moves at once");
            Assert.That(repeat.Step(Left, 0.5f), Is.Null, "and waits the whole delay again");
        }

        private static TacticsRulesSpec Rules()
        {
            return new TacticsRulesSpec(cursorRepeatDelaySeconds: Delay, cursorRepeatIntervalSeconds: Interval);
        }
    }
}
