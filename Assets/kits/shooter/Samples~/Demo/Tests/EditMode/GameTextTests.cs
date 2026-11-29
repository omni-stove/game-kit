using System;
using GameKit.Core;
using Shooter.Runtime;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // 引き方そのものの動きをここで確かめないのは、core の TextLookupTests が確かめるため。
    public sealed class GameTextTests
    {
        private Func<ITextSource> _before;

        [SetUp]
        public void SetUp()
        {
            _before = GameText.Source;
        }

        [TearDown]
        public void TearDown()
        {
            GameText.Use(_before);
        }

        [Test]
        public void UseReplacesTheSource()
        {
            Func<ITextSource> source = () => null;

            GameText.Use(source);

            Assert.That(ReferenceEquals(GameText.Source, source), Is.True);
            Assert.That(GameText.Get("hud.reloading"), Is.EqualTo("hud.reloading"));
        }

        [Test]
        public void TheEnglishTableFormatsTheHudInEnglish()
        {
            var english = JapaneseGameTextSetUp.LoadTable(GameLanguage.English);
            GameText.Use(() => english);

            Assert.That(GameText.Resolve(new LocalizedText("hud.reloading")), Is.EqualTo("Reloading"));
            Assert.That(GameText.Resolve(new LocalizedText("hud.respawn", 3)), Is.EqualTo("Respawn in 3 s"));
            Assert.That(GameText.Resolve(new LocalizedText("hud.wins", new LocalizedText("hud.team.alpha"))), Is.EqualTo("ALPHA wins"));
            Assert.That(GameText.Format("hud.wins", new LocalizedText("hud.team.alpha")), Is.EqualTo("ALPHA wins"));
            Assert.That(GameText.Resolve(new LocalizedText("hud.scoreboard.you")), Is.EqualTo("You"));
            Assert.That(SubtitleText.Format(new SoundCue(SoundCueKinds.GunshotId, SoundCueDirection.BackLeft, SubtitleText.Spec.FarDistance)), Is.EqualTo("[Gunshot back left far]"));
            Assert.That(GameText.Resolve(new LocalizedText("hud.zone.closed")), Is.EqualTo("Final zone"));
        }

        [Test]
        public void TheDefaultTextSourceIsTheStringTableOfTheCurrentLanguage()
        {
            var source = Localizer.CurrentTextSource();

            Assert.That(source, Is.InstanceOf<StringTable>());
            Assert.That(source, Is.SameAs(Localizer.TableOf(Localizer.Language)));
        }

        [Test]
        public void GameTextReadsTheDefaultTextSourceWhenGivenIt()
        {
            GameText.Use(Localizer.CurrentTextSource);
            var table = Localizer.TableOf(Localizer.Language);

            Assert.That(GameText.Get("settings.title"), Is.EqualTo(table.Get("settings.title")));
        }
    }
}
