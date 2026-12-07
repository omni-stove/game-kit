using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheBrawlerTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Brawler]"));
            Assert.That(ContentLog.SourceMissing(Log.Tag, "Brawler/rules"), Is.EqualTo("[Brawler] no 'Brawler/rules' was found; using the built-in defaults"));
            Assert.That(ContentLog.SourceRejected(Log.Tag, "rules: broken"), Is.EqualTo("[Brawler] rules: broken; using the built-in defaults"));
            Assert.That(
                ContentLog.ContentRejected(Log.Tag, "enemy 'a' is lost"),
                Is.EqualTo("[Brawler] the JSON files do not fit together (enemy 'a' is lost); using the built-in defaults for all of them"));
        }

        [Test]
        public void ThePlayLinesNameWhatWasStartedOrCouldNotBeUsed()
        {
            Assert.That(
                Log.NoInputActions("Resources/Brawler/input.json"),
                Is.EqualTo("[Brawler] no input actions at Resources/Brawler/input.json; the game cannot be played"));
            Assert.That(
                Log.InputActionsRejected("my-input", "no map"),
                Is.EqualTo("[Brawler] the input actions 'my-input' could not be used: no map"));
            Assert.That(Log.StageMissing("moon", "street"), Is.EqualTo("[Brawler] no stage has the id 'moon'; playing 'street' instead"));
            Assert.That(Log.Started("street", 3, 2), Is.EqualTo("[Brawler] started stage 'street' with 3 sections and 2 lives to spare"));
        }

        [Test]
        public void EachGameEventBecomesOneLine()
        {
            Assert.That(Log.Line(new GameEvent(GameEventKind.SectionLocked, "alley")), Is.EqualTo("[Brawler] locked in section 'alley'"));
            Assert.That(Log.Line(new GameEvent(GameEventKind.SectionCleared, "alley")), Is.EqualTo("[Brawler] cleared section 'alley'"));
            Assert.That(
                Log.Line(new GameEvent(GameEventKind.KnockedDown, "alley", "grunt", 3)),
                Is.EqualTo("[Brawler] knocked down 'grunt' #3 in section 'alley'"));
            Assert.That(
                Log.Line(new GameEvent(GameEventKind.Defeated, "alley", "brute", 4, 300, 1200)),
                Is.EqualTo("[Brawler] defeated 'brute' #4 in section 'alley' for 300 (score 1200)"));
            Assert.That(Log.Line(new GameEvent(GameEventKind.PropBroken, "alley", "food")), Is.EqualTo("[Brawler] broke a prop in section 'alley', dropping 'food'"));
            Assert.That(Log.Line(new GameEvent(GameEventKind.PropBroken, "alley")), Is.EqualTo("[Brawler] broke a prop in section 'alley'"));
            Assert.That(
                Log.Line(new GameEvent(GameEventKind.PickedUp, "alley", "food", amount: 30, score: 100)),
                Is.EqualTo("[Brawler] picked up 'food', healing 30 (score 100)"));
            Assert.That(Log.Line(new GameEvent(GameEventKind.LifeLost, "yard", amount: 1)), Is.EqualTo("[Brawler] lost a life in section 'yard' (1 left)"));
            Assert.That(Log.Line(new GameEvent(GameEventKind.Won, "yard", score: 6400)), Is.EqualTo("[Brawler] Won with score 6400"));
            Assert.That(Log.Line(new GameEvent(GameEventKind.Lost, "yard", score: 900)), Is.EqualTo("[Brawler] Lost in section 'yard' with score 900"));
        }
    }
}
