using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class QuestJournalTests
    {
        private const string _text = "{\"quests\": ["
            + "{\"id\": \"first-steps\", \"objectives\": [{\"id\": \"elder\", \"kind\": \"talk\", \"target\": \"elder\"}]},"
            + "{\"id\": \"wolves\", \"prerequisites\": [\"first-steps\"], \"rewardKeys\": [\"reward.gold.small\"],"
            + " \"objectives\": [{\"id\": \"hunt\", \"kind\": \"defeat\", \"target\": \"wolf\", \"count\": 3},"
            + " {\"id\": \"pelts\", \"kind\": \"collect\", \"count\": 2}]},"
            + "{\"id\": \"deliver\", \"autoComplete\": false, \"objectives\": [{\"id\": \"letter\", \"kind\": \"collect\", \"target\": \"letter\"}]},"
            + "{\"id\": \"welcome\"}"
            + "]}";

        private static QuestSpec Spec() => QuestJson.Parse(_text, "quests.json");

        [Test]
        public void AQuestIsNotAcceptedUntilItsPrerequisitesAreCompleted()
        {
            var journal = new QuestJournal(Spec());

            Assert.That(journal.StatusOf("wolves"), Is.EqualTo(QuestStatus.NotAccepted));
            Assert.That(journal.Accept("wolves"), Is.EqualTo(QuestRefusal.PrerequisitesNotCompleted));
            Assert.That(journal.Accept("first-steps"), Is.EqualTo(QuestRefusal.None));
            Assert.That(journal.Accept("wolves"), Is.EqualTo(QuestRefusal.PrerequisitesNotCompleted));

            Assert.That(journal.Report(QuestSpec.TalkKind, "elder"), Is.EqualTo(1));

            Assert.That(journal.StatusOf("first-steps"), Is.EqualTo(QuestStatus.Completed));
            Assert.That(journal.Accept("wolves"), Is.EqualTo(QuestRefusal.None));
            Assert.That(journal.StatusOf("wolves"), Is.EqualTo(QuestStatus.Active));
        }

        [Test]
        public void AcceptingTwiceOrAnUnknownQuestIsRefused()
        {
            var journal = new QuestJournal(Spec());

            Assert.That(journal.Accept("first-steps"), Is.EqualTo(QuestRefusal.None));
            Assert.That(journal.Accept("first-steps"), Is.EqualTo(QuestRefusal.AlreadyAccepted));
            Assert.That(journal.Accept("dragons"), Is.EqualTo(QuestRefusal.UnknownQuest));
            Assert.That(journal.Accept(null), Is.EqualTo(QuestRefusal.UnknownQuest));
        }

        [Test]
        public void ReportsCountOnlyMatchingObjectivesOfActiveQuestsUpToTheirTarget()
        {
            var journal = Accepted();

            Assert.That(journal.Report(QuestSpec.DefeatKind, "bear"), Is.Zero);
            Assert.That(journal.Report(QuestSpec.DefeatKind, "wolf", 2), Is.EqualTo(1));
            Assert.That(journal.CountOf("wolves", "hunt"), Is.EqualTo(2));

            Assert.That(journal.Report(QuestSpec.DefeatKind, "wolf", 5), Is.EqualTo(1));
            Assert.That(journal.CountOf("wolves", "hunt"), Is.EqualTo(3));
            Assert.That(journal.Report(QuestSpec.DefeatKind, "wolf"), Is.Zero);

            // 相手を決めていない目的は、どの相手の知らせでも数える。
            Assert.That(journal.Report(QuestSpec.CollectKind, "pelt"), Is.EqualTo(1));
            Assert.That(journal.CountOf("wolves", "pelts"), Is.EqualTo(1));
            Assert.That(journal.StatusOf("wolves"), Is.EqualTo(QuestStatus.Active));
        }

        [Test]
        public void AQuestCompletesByItselfWhenEveryObjectiveIsDone()
        {
            var journal = Accepted();
            var completed = new List<string>();
            journal.Completed += quest => completed.Add(quest.Id);

            journal.Report(QuestSpec.DefeatKind, "wolf", 3);
            Assert.That(journal.AreObjectivesDone("wolves"), Is.False);
            Assert.That(journal.Advance("wolves", "pelts", 2), Is.EqualTo(QuestRefusal.None));

            Assert.That(journal.StatusOf("wolves"), Is.EqualTo(QuestStatus.Completed));
            Assert.That(completed, Is.EqualTo(new List<string> { "wolves" }));
            Assert.That(journal.Spec.Find(completed[0]).RewardKeys[0], Is.EqualTo("reward.gold.small"));
            Assert.That(journal.Advance("wolves", "pelts"), Is.EqualTo(QuestRefusal.NotActive));
        }

        [Test]
        public void AQuestWithoutAutoCompleteWaitsForComplete()
        {
            var journal = new QuestJournal(Spec());
            journal.Accept("deliver");

            Assert.That(journal.Complete("deliver"), Is.EqualTo(QuestRefusal.ObjectivesNotDone));
            journal.Report(QuestSpec.CollectKind, "letter");

            Assert.That(journal.AreObjectivesDone("deliver"), Is.True);
            Assert.That(journal.StatusOf("deliver"), Is.EqualTo(QuestStatus.Active));
            Assert.That(journal.Complete("deliver"), Is.EqualTo(QuestRefusal.None));
            Assert.That(journal.StatusOf("deliver"), Is.EqualTo(QuestStatus.Completed));
            Assert.That(journal.Complete("deliver"), Is.EqualTo(QuestRefusal.NotActive));
        }

        [Test]
        public void AQuestWithoutObjectivesCompletesWhenAccepted()
        {
            var journal = new QuestJournal(Spec());

            journal.Accept("welcome");

            Assert.That(journal.StatusOf("welcome"), Is.EqualTo(QuestStatus.Completed));
        }

        [Test]
        public void AFailedQuestStopsCounting()
        {
            var journal = Accepted();
            var failed = new List<string>();
            journal.Failed += quest => failed.Add(quest.Id);

            Assert.That(journal.Fail("wolves"), Is.EqualTo(QuestRefusal.None));

            Assert.That(failed, Is.EqualTo(new List<string> { "wolves" }));
            Assert.That(journal.StatusOf("wolves"), Is.EqualTo(QuestStatus.Failed));
            Assert.That(journal.Report(QuestSpec.DefeatKind, "wolf"), Is.Zero);
            Assert.That(journal.Fail("wolves"), Is.EqualTo(QuestRefusal.NotActive));
            Assert.That(journal.Accept("wolves"), Is.EqualTo(QuestRefusal.AlreadyAccepted));
        }

        [Test]
        public void AdvancingAnUnknownObjectiveOrQuestIsRefused()
        {
            var journal = Accepted();

            Assert.That(journal.Advance("wolves", "dragons"), Is.EqualTo(QuestRefusal.UnknownObjective));
            Assert.That(journal.Advance("dragons", "hunt"), Is.EqualTo(QuestRefusal.UnknownQuest));
            Assert.That(journal.Advance("deliver", "letter"), Is.EqualTo(QuestRefusal.NotActive));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => journal.Advance("wolves", "hunt", 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => journal.Report(QuestSpec.DefeatKind, "wolf", 0));
        }

        [Test]
        public void TheProgressListsEveryObjectiveInAcceptOrder()
        {
            var journal = Accepted();
            journal.Report(QuestSpec.DefeatKind, "wolf");

            var progress = journal.Progress;

            Assert.That(progress.Count, Is.EqualTo(2));
            Assert.That(progress[0].ToString(), Is.EqualTo("first-steps Completed elder=1"));
            Assert.That(progress[1].ToString(), Is.EqualTo("wolves Active hunt=1 pelts=0"));
            Assert.That(journal.Find("deliver"), Is.Null);
        }

        [Test]
        public void SavedProgressOfQuestsAndObjectivesNoLongerInTheTableIsDropped()
        {
            var saved = new[]
            {
                new QuestProgress("wolves", QuestStatus.Active, new Dictionary<string, int> { ["hunt"] = 9, ["skins"] = 4 }),
                new QuestProgress("dragons", QuestStatus.Active),
            };

            var journal = new QuestJournal(Spec(), saved);

            Assert.That(journal.Progress.Count, Is.EqualTo(1));
            Assert.That(journal.CountOf("wolves", "hunt"), Is.EqualTo(3));
            Assert.That(journal.CountOf("wolves", "pelts"), Is.Zero);
            Assert.That(journal.Find("wolves").Counts.ContainsKey("skins"), Is.False);
        }

        [Test]
        public void ALoweredTargetCompletesAnAutoCompleteQuestWhenItIsLoaded()
        {
            var saved = new[]
            {
                new QuestProgress("wolves", QuestStatus.Active, new Dictionary<string, int> { ["hunt"] = 5, ["pelts"] = 2 }),
                new QuestProgress("deliver", QuestStatus.Active, new Dictionary<string, int> { ["letter"] = 1 }),
            };

            var journal = new QuestJournal(Spec(), saved);
            var completed = new List<string>();
            journal.Completed += quest => completed.Add(quest.Id);

            Assert.That(journal.StatusOf("wolves"), Is.EqualTo(QuestStatus.Active));

            journal.CompleteLoaded();

            Assert.That(journal.StatusOf("wolves"), Is.EqualTo(QuestStatus.Completed));
            Assert.That(journal.StatusOf("deliver"), Is.EqualTo(QuestStatus.Active));
            Assert.That(completed, Is.EqualTo(new List<string> { "wolves" }));

            journal.CompleteLoaded();

            Assert.That(completed, Is.EqualTo(new List<string> { "wolves" }));
        }

        [Test]
        public void TheSameQuestSavedTwiceIsRefused()
        {
            var saved = new[] { new QuestProgress("wolves", QuestStatus.Active), new QuestProgress("wolves", QuestStatus.Failed) };

            Assert.Throws<System.ArgumentException>(() => new QuestJournal(Spec(), saved));
        }

        private static QuestJournal Accepted()
        {
            var journal = new QuestJournal(Spec());
            journal.Accept("first-steps");
            journal.Report(QuestSpec.TalkKind, "elder");
            journal.Accept("wolves");
            return journal;
        }
    }
}
