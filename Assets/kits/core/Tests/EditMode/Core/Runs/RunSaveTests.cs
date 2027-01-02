using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RunSaveTests
    {
        [Test]
        public void TheSavedTextIsWrittenInAFixedForm()
        {
            var state = RunState.Start(RunFixture.Spec(), 42, RunFixture.Unlocked(RunFixture.Merchant));

            Assert.That(
                RunSave.ToJson(state),
                Is.EqualTo("{\"version\":1,\"seed\":42,\"unlocks\":[\"merchant\"],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}"));
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            const string saved = "{\"version\":1,\"seed\":42,\"unlocks\":[\"merchant\"],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}";

            var loaded = RunSave.FromJson(RunFixture.Spec(), saved, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(RunSave.ToJson(loaded), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheProblem()
        {
            var loaded = RunSave.FromJson(
                RunFixture.Spec(), "{\"version\":2,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}", out var problem);

            Assert.That(loaded, Is.Null);
            Assert.That(problem, Is.EqualTo("the saved run has an unknown version: version 2 is newer than the current version 1"));
        }

        [TestCase(7, 0)]
        [TestCase(7, 2)]
        [TestCase(-15, 3)]
        [TestCase(1234, 5)]
        public void SavingMidRunAndLoadingContinuesWithTheSameRoomsAndRewards(int seed, int stepsBeforeSaving)
        {
            var spec = RunFixture.Spec();
            var unlocked = RunFixture.Unlocked(RunFixture.Merchant);
            var played = RunState.Start(spec, seed, unlocked);
            for (var i = 0; i < stepsBeforeSaving; i++)
            {
                Step(played, new List<string>());
            }

            var saved = RunSave.ToJson(played);
            var loaded = RunSave.FromJson(RunFixture.Spec(), saved, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(RunSave.ToJson(loaded), Is.EqualTo(saved));
            Assert.That(RunFixture.Describe(loaded.Map), Is.EqualTo(RunFixture.Describe(played.Map)));

            var playedLog = new List<string>();
            var loadedLog = new List<string>();
            for (var i = 0; i < 10; i++)
            {
                Step(played, playedLog);
                Step(loaded, loadedLog);
            }

            Assert.That(loadedLog, Is.EqualTo(playedLog));
            Assert.That(loaded.Rewards, Is.EqualTo(played.Rewards));
            Assert.That(RunSave.ToJson(loaded), Is.EqualTo(RunSave.ToJson(played)));
        }

        [Test]
        public void AnOfferShownBeforeSavingIsTheOfferAfterLoading()
        {
            var spec = RunFixture.Spec();
            var state = RunState.Start(spec, 77, RunUnlockSet.Empty);
            state.MoveTo(state.Current.Next[0]);
            var offer = state.DrawOffer();

            var loaded = RunSave.FromJson(spec, RunSave.ToJson(state), out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(loaded.Offer, Is.EqualTo(offer));
            Assert.That(loaded.DrawOffer(), Is.EqualTo(offer));
            Assert.That(loaded.OffersDrawn, Is.EqualTo(1));
            Assert.That(loaded.Take(offer[2]), Is.EqualTo(RunRefusal.None));
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{\"version\":2,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":4294967296,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[\"ghost\"],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0,0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0,999],\"offersDrawn\":0,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":-1,\"offer\":[],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[\"charm\"],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":1,\"offer\":[\"ghost\"],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":1,\"offer\":[\"charm\",\"charm\"],\"rewards\":[]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[{\"id\":\"ghost\",\"count\":1}]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[{\"id\":\"shield\",\"count\":2}]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[{\"id\":\"blade\",\"count\":0}]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[{\"id\":\"blade\",\"count\":1},{\"id\":\"blade\",\"count\":1}]}")]
        [TestCase("{\"version\":1,\"seed\":1,\"unlocks\":[],\"path\":[0],\"offersDrawn\":0,\"offer\":[],\"rewards\":[\"blade\"]}")]
        public void ABrokenSaveIsRefusedWithAProblem(string text)
        {
            var loaded = RunSave.FromJson(RunFixture.Spec(), text, out var problem);

            Assert.That(loaded, Is.Null);
            Assert.That(problem, Is.Not.Null.And.Not.Empty);
        }

        // 部屋の Next から通った数で選ぶ。読み直した側と同じ手を打つため、乱数を使わずに決める。
        private static void Step(RunState state, List<string> log)
        {
            var offer = state.DrawOffer();
            log.Add("offer " + string.Join(",", offer));
            if (offer.Count > 0)
            {
                var pick = offer[state.Path.Count % offer.Count];
                state.Take(pick);
                log.Add("take " + pick);
            }

            if (!state.IsFinished)
            {
                var next = state.Current.Next[state.Path.Count % state.Current.Next.Count];
                state.MoveTo(next);
                log.Add("room " + state.Current);
            }
        }
    }
}
