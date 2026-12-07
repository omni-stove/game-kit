using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class MoveJsonTests
    {
        private const string _source = "moves.json";

        private static readonly string[] _missingMessage = { "[Brawler] no 'moves.json' was found; using the built-in defaults" };

        private const string _starters =
            "\"starters\": { \"light\": \"a\", \"jumpAttack\": \"a\", \"dashAttack\": \"a\", \"grab\": \"g\", \"special\": \"a\" }";

        private const string _grab = "{ \"id\": \"g\", \"startup\": 2, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 3, \"knockdown\": true, \"grab\": true }";

        [Test]
        public void EveryItemOfAMoveWrittenIsRead()
        {
            var catalog = MoveJson.Parse(
                "{ " + _starters + ", \"moves\": [ " + _grab + ", { \"id\": \"a\", \"startup\": 5, \"active\": 3, \"recovery\": 7, "
                + "\"boxX\": 0.5, \"boxY\": 0.25, \"boxWidth\": 0.75, \"boxHeight\": 0.5, \"damage\": 6, \"hitstun\": 12, \"knockback\": 1.5, "
                + "\"launch\": 2, \"knockdown\": true, \"hitStop\": \"medium\", \"next\": \"b\", \"healthCost\": 4, \"advance\": 3, \"invincible\": 2 }, "
                + "{ \"id\": \"b\", \"startup\": 1, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1 } ] }",
                _source);

            var move = catalog.Find("a");
            Assert.That(move.Startup, Is.EqualTo(5));
            Assert.That(move.Active, Is.EqualTo(3));
            Assert.That(move.Recovery, Is.EqualTo(7));
            Assert.That(move.TotalFrames, Is.EqualTo(15));
            Assert.That(move.BoxX, Is.EqualTo(0.5f));
            Assert.That(move.BoxY, Is.EqualTo(0.25f));
            Assert.That(move.BoxWidth, Is.EqualTo(0.75f));
            Assert.That(move.BoxHeight, Is.EqualTo(0.5f));
            Assert.That(move.Damage, Is.EqualTo(6));
            Assert.That(move.Hitstun, Is.EqualTo(12));
            Assert.That(move.Knockback, Is.EqualTo(1.5f));
            Assert.That(move.Launch, Is.EqualTo(2f));
            Assert.That(move.Knockdown, Is.True);
            Assert.That(move.HitStop, Is.EqualTo(HitStopSpec.MediumId));
            Assert.That(move.Next, Is.EqualTo("b"));
            Assert.That(move.HealthCost, Is.EqualTo(4));
            Assert.That(move.Advance, Is.EqualTo(3f));
            Assert.That(move.Invincible, Is.EqualTo(2));
            Assert.That(move.Grab, Is.False);
            Assert.That(catalog.Find("g").Grab, Is.True);
            Assert.That(catalog.Light, Is.SameAs(move));
            Assert.That(catalog.Grab, Is.SameAs(catalog.Find("g")));
        }

        [Test]
        public void ItemsLeftOutOfAMoveKeepTheirDefaults()
        {
            var catalog = MoveJson.Parse(
                "{ " + _starters + ", \"moves\": [ " + _grab + ", { \"id\": \"a\", \"startup\": 1, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1 } ] }",
                _source);

            var move = catalog.Find("a");
            Assert.That(move.Recovery, Is.EqualTo(0));
            Assert.That(move.BoxX, Is.EqualTo(0f));
            Assert.That(move.HitStop, Is.EqualTo(HitStopSpec.LightId));
            Assert.That(move.Next, Is.Null);
            Assert.That(move.HealthCost, Is.EqualTo(0));
            Assert.That(move.Knockdown, Is.False);
        }

        [Test]
        public void LeavingOutTheMovesUsesTheBuiltInMoves()
        {
            Assert.That(MoveJson.Parse("{ }", _source), Is.SameAs(MoveCatalog.Default));
        }

        [Test]
        public void MovesAreLookedUpById()
        {
            var catalog = MoveCatalog.Default;

            Assert.That(catalog.Find("jab2").Id, Is.EqualTo("jab2"));
            Assert.That(catalog.Find("nothing"), Is.Null);
            Assert.That(catalog.Find(null), Is.Null);
        }

        [Test]
        public void AMoveThatCannotWorkIsRefusedAtItsItem()
        {
            Assert.That(Refused("{ \"id\": \"a\", \"startup\": 0, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1 }"), Is.EqualTo("moves[1].startup"));
            Assert.That(Refused("{ \"id\": \"a\", \"startup\": 1, \"active\": 1, \"boxWidth\": 0, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1 }"), Is.EqualTo("moves[1].boxWidth"));

            // 浮かせもしないのにのけぞりが 0 だと、当てても相手が止まらない。
            Assert.That(Refused("{ \"id\": \"a\", \"startup\": 1, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1 }"), Is.EqualTo("moves[1].hitstun"));
            Assert.That(Refused("{ \"id\": \"a\", \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1 }"), Is.EqualTo("moves[1].startup"));
        }

        [Test]
        public void ChainingIntoAMoveThatIsNotThereIsRefused()
        {
            Assert.That(Refused("{ \"id\": \"a\", \"startup\": 1, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1, \"next\": \"z\" }"), Is.EqualTo("moves"));
        }

        [Test]
        public void AChainThatLoopsBackIsRefused()
        {
            Assert.That(
                Refused(
                    "{ \"id\": \"a\", \"startup\": 1, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1, \"next\": \"b\" }, "
                    + "{ \"id\": \"b\", \"startup\": 1, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1, \"next\": \"a\" }"),
                Is.EqualTo("moves"));
        }

        [Test]
        public void TheSameIdTwiceIsRefused()
        {
            Assert.That(
                Refused(
                    "{ \"id\": \"a\", \"startup\": 1, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1 }, "
                    + "{ \"id\": \"a\", \"startup\": 2, \"active\": 1, \"boxWidth\": 1, \"boxHeight\": 1, \"damage\": 1, \"hitstun\": 1 }"),
                Is.EqualTo("moves[2].id"));
        }

        [Test]
        public void AStarterThatNamesNoMoveIsRefusedAtTheStarter()
        {
            var e = Assert.Throws<TuningJsonException>(() => MoveJson.Parse(
                "{ \"starters\": { \"light\": \"nothing\" } }",
                _source));

            Assert.That(e.Item, Is.EqualTo("starters.light"));
        }

        [Test]
        public void TheGrabStarterMustNameAGrab()
        {
            var e = Assert.Throws<TuningJsonException>(() => MoveJson.Parse(
                "{ \"starters\": { \"grab\": \"jab1\" } }",
                _source));

            Assert.That(e.Item, Is.EqualTo("starters.grab"));
        }

        [Test]
        public void AMissingFileFallsBackToTheBuiltInMovesAndSaysSo()
        {
            var problems = new List<string>();

            Assert.That(MoveJson.Read(null, _source, problems), Is.SameAs(MoveCatalog.Default));
            Assert.That(problems, Is.EqualTo(_missingMessage));
        }

        [Test]
        public void ARefusedFileFallsBackToTheBuiltInMoves()
        {
            var problems = new List<string>();

            Assert.That(MoveJson.Read("{ \"moves\": 1 }", _source, problems), Is.SameAs(MoveCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
        }

        private static string Refused(string moves)
        {
            return Assert.Throws<TuningJsonException>(() => MoveJson.Parse("{ " + _starters + ", \"moves\": [ " + _grab + ", " + moves + " ] }", _source)).Item;
        }
    }
}
