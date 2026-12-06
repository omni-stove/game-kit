using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class RtsMatchLogTests
    {
        [Test]
        public void MatchEventsBecomeTaggedLines()
        {
            Assert.That(
                RtsMatchLog.Describe(new MatchEvent(MatchEventKind.UnitSpawned, 12, 9, "blue", "worker")),
                Is.EqualTo("[Rts] tick 12 faction 'blue' got unit 9 ('worker')"));
            Assert.That(
                RtsMatchLog.Describe(new MatchEvent(MatchEventKind.BuildingDestroyed, 40, 6, "red", "headquarters")),
                Is.EqualTo("[Rts] tick 40 building 6 ('headquarters') of faction 'red' was destroyed"));
            Assert.That(
                RtsMatchLog.Describe(new MatchEvent(MatchEventKind.OrderRefused, 3, 4, "blue", "gather")),
                Is.EqualTo("[Rts] tick 3 unit 4 of faction 'blue' refused the order 'gather'"));
        }

        [Test]
        public void TheEndAndDefeatsUseTheSameLinesAsLog()
        {
            Assert.That(RtsMatchLog.Describe(new MatchEvent(MatchEventKind.Ended, 50, 0, "blue", null)), Is.EqualTo(Log.Ended(50, "blue")));
            Assert.That(RtsMatchLog.Describe(new MatchEvent(MatchEventKind.Ended, 50, 0, null, null)), Is.EqualTo(Log.Ended(50, null)));
            Assert.That(RtsMatchLog.Describe(new MatchEvent(MatchEventKind.FactionDefeated, 50, 0, "red", null)), Is.EqualTo(Log.FactionDefeated(50, "red")));
        }

        [Test]
        public void FinishedOrdersAreNotLogged()
        {
            Assert.That(RtsMatchLog.Describe(new MatchEvent(MatchEventKind.OrderDone, 3, 4, "blue", "move")), Is.Null);
        }

        [Test]
        public void EconomyEventsBecomeTaggedLines()
        {
            Assert.That(
                RtsMatchLog.Describe(new EconomyEvent(EconomyEventKind.Produced, 80, 15, 2, "blue", "soldier", 0)),
                Is.EqualTo("[Rts] tick 80 building 2 of faction 'blue' produced unit 15 ('soldier')"));
            Assert.That(
                RtsMatchLog.Describe(new EconomyEvent(EconomyEventKind.Delivered, 81, 3, 2, "blue", "ore", 8)),
                Is.EqualTo("[Rts] tick 81 unit 3 of faction 'blue' delivered 8 'ore'"));
        }

        [Test]
        public void RequestsAndRefusalsBecomeTaggedLines()
        {
            Assert.That(RtsMatchLog.Issued(7, "blue", "move", 3), Is.EqualTo("[Rts] tick 7 faction 'blue' ordered 3 unit(s) to 'move'"));
            Assert.That(
                RtsMatchLog.Refused(7, "blue", "soldier", EconomyRefusal.NotEnoughResources),
                Is.EqualTo("[Rts] tick 7 faction 'blue' could not get 'soldier': NotEnoughResources"));
            Assert.That(RtsMatchLog.Queued(7, "blue", 2, "worker"), Is.EqualTo("[Rts] tick 7 faction 'blue' queued 'worker' at building 2"));
            Assert.That(RtsMatchLog.Started("crossing", "blue"), Is.EqualTo("[Rts] the match on map 'crossing' started; playing faction 'blue'"));
        }
    }
}
