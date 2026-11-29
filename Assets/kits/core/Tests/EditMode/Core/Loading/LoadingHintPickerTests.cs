using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LoadingHintPickerTests
    {
        private const string _reload = "hint.reload";
        private const string _cover = "hint.cover";
        private const string _arenaRoutes = "hint.arena.routes";
        private const string _arenaFirstMatch = "hint.arena.first-match";

        private static readonly string[] _noTags = Array.Empty<string>();
        private static readonly string[] _arena = { "arena" };
        private static readonly string[] _arenaBeginner = { "arena", "beginner" };
        private static readonly string[] _beginner = { "beginner" };
        private static readonly string[] _upperArena = { "Arena" };
        private static readonly string[] _paddedArena = { " arena " };
        private static readonly string[] _reloadCover = { _reload, _cover };
        private static readonly string[] _reloadCoverRoutes = { _reload, _cover, _arenaRoutes };

        [Test]
        public void TheWeightsSplitTheFractionInSpecOrder()
        {
            // 条件の無い二つだけが残り、重みの合計は 4。reload が [0, 0.25)、cover が [0.25, 1)。
            Assert.That(Fresh().Pick(_noTags, 0.0).TextKey, Is.EqualTo(_reload));
            Assert.That(Fresh().Pick(_noTags, 0.24).TextKey, Is.EqualTo(_reload));
            Assert.That(Fresh().Pick(_noTags, 0.25).TextKey, Is.EqualTo(_cover));
            Assert.That(Fresh().Pick(_noTags, 0.99).TextKey, Is.EqualTo(_cover));
        }

        [Test]
        public void TheSameHintIsNotShownTwiceInARow()
        {
            var picker = Fresh();

            Assert.That(picker.LastTextKey, Is.Null);
            Assert.That(picker.Pick(_noTags, 0.0).TextKey, Is.EqualTo(_reload));
            Assert.That(picker.LastTextKey, Is.EqualTo(_reload));

            // reload を外すと cover だけが残るので、同じ値でも cover になる。
            Assert.That(picker.Pick(_noTags, 0.0).TextKey, Is.EqualTo(_cover));
            Assert.That(picker.Pick(_noTags, 0.99).TextKey, Is.EqualTo(_reload));

            // reload を外した arena の候補は cover (3)・routes (1)・first-match は条件外。合計 4 で 0.8 は 3.2 なので routes。
            Assert.That(picker.Pick(_arena, 0.8).TextKey, Is.EqualTo(_arenaRoutes));
            Assert.That(picker.Pick(_arena, 0.8).TextKey, Is.EqualTo(_cover), "routes was just shown, so the 4-weight pool is reload and cover");
        }

        [Test]
        public void ALoneMatchingHintIsShownAgainRatherThanNothing()
        {
            var picker = new LoadingHintPicker(new LoadingHintSpec(new[] { new LoadingHint(_reload) }));

            Assert.That(picker.Pick(_noTags, 0.5).TextKey, Is.EqualTo(_reload));
            Assert.That(picker.Pick(_noTags, 0.5).TextKey, Is.EqualTo(_reload));
            Assert.That(picker.Candidates(_noTags).Count, Is.EqualTo(1));
        }

        [Test]
        public void ForgettingLetsTheLastHintComeBack()
        {
            var picker = Fresh();
            picker.Pick(_noTags, 0.0);

            picker.Forget();

            Assert.That(picker.LastTextKey, Is.Null);
            Assert.That(picker.Pick(_noTags, 0.0).TextKey, Is.EqualTo(_reload));
        }

        [Test]
        public void AHintIsOnlyOfferedWhenEveryOneOfItsTagsIsActive()
        {
            var picker = Fresh();

            Assert.That(Keys(picker.Candidates(_noTags)), Is.EqualTo(new[] { _reload, _cover }));
            Assert.That(Keys(picker.Candidates(_arena)), Is.EqualTo(new[] { _reload, _cover, _arenaRoutes }));
            Assert.That(Keys(picker.Candidates(_beginner)), Is.EqualTo(_reloadCover));
            Assert.That(Keys(picker.Candidates(_arenaBeginner)), Is.EqualTo(new[] { _reload, _cover, _arenaRoutes, _arenaFirstMatch }));
            Assert.That(Keys(picker.Candidates(_upperArena)), Is.EqualTo(_reloadCover), "tags are matched exactly");
            Assert.That(Keys(picker.Candidates(_paddedArena)), Is.EqualTo(_reloadCoverRoutes), "active tags are trimmed like the spec's");
            Assert.That(picker.LastTextKey, Is.Null, "listing the candidates records nothing");
        }

        [Test]
        public void TheFractionPicksAmongTheFilteredHintsOnly()
        {
            // arena と beginner で 4 つすべて: 1 + 3 + 1 + 5 = 10。first-match は [0.5, 1)。
            Assert.That(Fresh().Pick(_arenaBeginner, 0.39).TextKey, Is.EqualTo(_cover));
            Assert.That(Fresh().Pick(_arenaBeginner, 0.4).TextKey, Is.EqualTo(_arenaRoutes));
            Assert.That(Fresh().Pick(_arenaBeginner, 0.5).TextKey, Is.EqualTo(_arenaFirstMatch));
        }

        [Test]
        public void NothingMatchingGivesNoHint()
        {
            var onlyTagged = new LoadingHintPicker(new LoadingHintSpec(new[] { new LoadingHint(_arenaRoutes, _arena) }));

            Assert.That(onlyTagged.Pick(_noTags, 0.5), Is.Null);
            Assert.That(onlyTagged.LastTextKey, Is.Null);
            Assert.That(new LoadingHintPicker(LoadingHintSpec.Default).Pick(_arena, 0.0), Is.Null);
        }

        [Test]
        public void NextDrawsFromTheGivenRandomAndAvoidsTheLastHint()
        {
            var picker = Fresh();
            var random = new Random(7);

            var previous = picker.Next(_arenaBeginner, random).TextKey;
            for (var i = 0; i < 50; i++)
            {
                var current = picker.Next(_arenaBeginner, random).TextKey;
                Assert.That(current, Is.Not.EqualTo(previous));
                previous = current;
            }
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var picker = Fresh();

            Assert.Throws<ArgumentNullException>(() => _ = new LoadingHintPicker(null));
            Assert.Throws<ArgumentNullException>(() => picker.Pick(null, 0.0));
            Assert.Throws<ArgumentException>(() => picker.Pick(new string[] { null }, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => picker.Pick(_noTags, 1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => picker.Pick(_noTags, -0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => picker.Pick(_noTags, double.NaN));
            Assert.Throws<ArgumentNullException>(() => picker.Next(_noTags, null));
            Assert.Throws<ArgumentNullException>(() => picker.Candidates(null));
            Assert.That(picker.LastTextKey, Is.Null, "a refused pick records nothing");
        }

        private static LoadingHintPicker Fresh()
        {
            return new LoadingHintPicker(new LoadingHintSpec(new[]
            {
                new LoadingHint(_reload),
                new LoadingHint(_cover, weight: 3f),
                new LoadingHint(_arenaRoutes, _arena),
                new LoadingHint(_arenaFirstMatch, _arenaBeginner, 5f),
            }));
        }

        private static string[] Keys(IReadOnlyList<LoadingHint> hints)
        {
            var keys = new string[hints.Count];
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i] = hints[i].TextKey;
            }

            return keys;
        }
    }
}
