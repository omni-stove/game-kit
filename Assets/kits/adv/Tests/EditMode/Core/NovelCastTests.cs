using System;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class NovelCastTests
    {
        [Test]
        public void EnteringANovelStageTakesItsPlaceAndClearsThePortrait()
        {
            var content = TestCase.Read();
            var cast = new NovelCast(content.Catalog);
            var opening = content.Chapters[0].Stages[0];
            var interlude = content.Chapters[0].Stages[1];

            Assert.That(cast.Enter(opening), Is.EqualTo(NovelCastChange.None), "nobody was on stage");
            Assert.That(cast.PlaceId, Is.EqualTo("cellar"));

            cast.Show(Said("l", "detective"));
            Assert.That(cast.Enter(interlude), Is.EqualTo(NovelCastChange.Exited));
            Assert.That(cast.PlaceId, Is.Empty, "the interlude has no place");
            Assert.That(cast.HasPortrait, Is.False);
        }

        [Test]
        public void AStageOfAnotherTypeHasNoPlace()
        {
            var cast = new NovelCast(TestCase.Read().Catalog);
            cast.Enter(TestCase.Read().Chapters[0].Stages[0]);

            cast.Enter(new StageSpec("search", "investigation", "cellar"));

            Assert.That(cast.PlaceId, Is.Empty);
        }

        [Test]
        public void TheSpeakerWithAPortraitEntersWithTheWrittenExpression()
        {
            var cast = new NovelCast(TestCase.Read().Catalog);

            Assert.That(cast.Show(Said("l1", "detective", "surprised")), Is.EqualTo(NovelCastChange.Entered));
            Assert.That(cast.CharacterId, Is.EqualTo("detective"));
            Assert.That(cast.ExpressionId, Is.EqualTo("surprised"));

            Assert.That(cast.Show(Said("l2", "detective", "calm")), Is.EqualTo(NovelCastChange.Expression));
            Assert.That(cast.ExpressionId, Is.EqualTo("calm"));

            Assert.That(cast.Show(Said("l3", "detective", "calm")), Is.EqualTo(NovelCastChange.None), "the same face again");
        }

        [Test]
        public void ALineWithoutAnExpressionKeepsTheFaceOrStartsWithTheFirst()
        {
            var cast = new NovelCast(TestCase.Read().Catalog);

            cast.Show(Said("l1", "detective"));
            Assert.That(cast.ExpressionId, Is.EqualTo("calm"), "the first expression of characters.json");

            cast.Show(Said("l2", "detective", "surprised"));
            Assert.That(cast.Show(Said("l3", "detective")), Is.EqualTo(NovelCastChange.None));
            Assert.That(cast.ExpressionId, Is.EqualTo("surprised"));

            Assert.That(cast.Show(Said("l4", "detective", "angry")), Is.EqualTo(NovelCastChange.None), "an expression the character lacks");
            Assert.That(cast.ExpressionId, Is.EqualTo("surprised"));
        }

        [Test]
        public void NarrationAndSpeakersWithoutAPortraitKeepTheStage()
        {
            var cast = new NovelCast(TestCase.Read().Catalog);
            cast.Show(Said("l1", "detective", "calm"));

            Assert.That(cast.Show(new StoryLine("l2")), Is.EqualTo(NovelCastChange.None), "narration");
            Assert.That(cast.Show(Said("l3", "narrator")), Is.EqualTo(NovelCastChange.None), "a character without expressions");
            Assert.That(cast.Show(Said("l4", "stranger")), Is.EqualTo(NovelCastChange.None), "a speaker who is not a character");
            Assert.That(cast.Show(new StoryLine("l5", "character.detective")), Is.EqualTo(NovelCastChange.None), "a name key without a speaker id");
            Assert.That(cast.CharacterId, Is.EqualTo("detective"));
        }

        [Test]
        public void AnotherCharacterReplacesTheOneOnStage()
        {
            var characters = "{\"characters\": ["
                + "{\"id\": \"detective\", \"nameKey\": \"character.detective\", \"expressionIds\": [\"calm\"]},"
                + "{\"id\": \"witness\", \"nameKey\": \"character.witness\", \"expressionIds\": [\"nervous\", \"angry\"]}"
                + "]}";
            var cast = new NovelCast(TestCase.Read(TestCase.Files(CaseFiles.CharactersFile, characters)).Catalog);
            cast.Show(Said("l1", "detective"));

            Assert.That(cast.Show(Said("l2", "witness")), Is.EqualTo(NovelCastChange.Replaced));
            Assert.That(cast.CharacterId, Is.EqualTo("witness"));
            Assert.That(cast.ExpressionId, Is.EqualTo("nervous"), "a new character does not take the face of the one before");
        }

        [Test]
        public void ClearingSaysWhetherSomeoneLeft()
        {
            var cast = new NovelCast(TestCase.Read().Catalog);

            Assert.That(cast.Clear(), Is.EqualTo(NovelCastChange.None));
            cast.Show(Said("l1", "detective"));
            Assert.That(cast.Clear(), Is.EqualTo(NovelCastChange.Exited));
            Assert.That(cast.CharacterId, Is.Empty);
            Assert.That(cast.ExpressionId, Is.Empty);
        }

        [Test]
        public void TheSpeakerIsFoundByTheCharacterId()
        {
            var cast = new NovelCast(TestCase.Read().Catalog);

            Assert.That(cast.FindSpeaker("detective").Id, Is.EqualTo("detective"));
            Assert.That(cast.FindSpeaker("character.detective"), Is.Null, "the name key is not the id");
            Assert.That(cast.FindSpeaker(string.Empty), Is.Null);
            Assert.That(cast.FindSpeaker(null), Is.Null);
        }

        [Test]
        public void TheSpeakerStaysWhenItsNameKeyChanges()
        {
            var characters = "{\"characters\": [{\"id\": \"detective\", \"nameKey\": \"name.renamed\", \"expressionIds\": [\"calm\", \"surprised\"]}]}";
            var cast = new NovelCast(TestCase.Read(TestCase.Files(CaseFiles.CharactersFile, characters)).Catalog);

            Assert.That(cast.Show(Said("l1", "detective")), Is.EqualTo(NovelCastChange.Entered));
            Assert.That(cast.CharacterId, Is.EqualTo("detective"));
        }

        [Test]
        public void RefusesMissingArguments()
        {
            var cast = new NovelCast(TestCase.Read().Catalog);

            Assert.Throws<ArgumentNullException>(() => new NovelCast(null));
            Assert.Throws<ArgumentNullException>(() => cast.Enter(null));
            Assert.Throws<ArgumentNullException>(() => cast.Show(null));
        }

        private static StoryLine Said(string lineKey, string speakerId, string expressionId = null)
        {
            return new StoryLine(lineKey, "character." + speakerId, expressionId, speakerId);
        }
    }
}
