using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class MusicCatalogTests
    {
        private readonly List<Object> _created = new List<Object>();
        private AudioClip _menu;
        private AudioClip _match;
        private AudioClip _victory;
        private AudioClip _defeat;
        private AudioClip _end;

        [SetUp]
        public void SetUp()
        {
            _menu = Clip("Menu");
            _match = Clip("Match");
            _victory = Clip("Victory");
            _defeat = Clip("Defeat");
            _end = Clip("End");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void TheCatalogFallsBackToTheEndClipForTheResults()
        {
            var catalog = Catalog();
            catalog.MatchEnd = _end;

            Assert.That(catalog.ClipFor(MusicCue.Victory), Is.SameAs(_end));
            Assert.That(catalog.ClipFor(MusicCue.Defeat), Is.SameAs(_end));
            Assert.That(catalog.ClipFor(MusicCue.MatchEnd), Is.SameAs(_end));
            Assert.That(catalog.ClipFor(MusicCue.Menu), Is.Null);
            Assert.That(catalog.ClipFor(MusicCue.None), Is.Null);
            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.ClipFor((MusicCue)99));

            catalog.Victory = _victory;
            Assert.That(catalog.ClipFor(MusicCue.Victory), Is.SameAs(_victory));
            Assert.That(catalog.ClipFor(MusicCue.Defeat), Is.SameAs(_end));
        }

        // 破棄された曲は ?? では null に見えないので、終わりの曲に回ることを確かめる
        [Test]
        public void ADestroyedResultClipFallsBackToTheEndClip()
        {
            var catalog = Catalog();
            catalog.MatchEnd = _end;
            catalog.Victory = _victory;

            Object.DestroyImmediate(_victory);

            Assert.That(catalog.ClipFor(MusicCue.Victory), Is.SameAs(_end));
        }

        [Test]
        public void OnlyTheEndMusicCanBeSetToPlayOnce()
        {
            var catalog = Catalog();

            Assert.That(catalog.LoopMatchEnd, Is.False);
            Assert.That(catalog.Loops(MusicCue.Menu), Is.True);
            Assert.That(catalog.Loops(MusicCue.Match), Is.True);
            Assert.That(catalog.Loops(MusicCue.Victory), Is.False);
            Assert.That(catalog.Loops(MusicCue.Defeat), Is.False);
            Assert.That(catalog.Loops(MusicCue.MatchEnd), Is.False);

            catalog.LoopMatchEnd = true;
            Assert.That(catalog.Loops(MusicCue.Victory), Is.True);
            Assert.That(catalog.Loops(MusicCue.Defeat), Is.True);
            Assert.That(catalog.Loops(MusicCue.MatchEnd), Is.True);
        }

        [Test]
        public void ANewCatalogStartsFromTheDefaultsAndClampsItsValues()
        {
            var catalog = Catalog();

            Assert.That(catalog.Volume, Is.EqualTo(MusicCatalog.DefaultVolume));
            Assert.That(catalog.FadeSeconds, Is.EqualTo(MusicCatalog.DefaultFadeSeconds));

            catalog.Volume = 3f;
            catalog.FadeSeconds = -1f;
            Assert.That(catalog.Volume, Is.EqualTo(1f));
            Assert.That(catalog.FadeSeconds, Is.EqualTo(0f));

            catalog.FadeSeconds = 99f;
            Assert.That(catalog.FadeSeconds, Is.EqualTo(MusicCatalog.MaxFadeSeconds));
        }

        [Test]
        public void ValidateNamesEveryMissingClip()
        {
            var catalog = Catalog();
            catalog.name = "Broken";

            var e = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(e.Message, Does.Contain("'Broken'").And.Contain("menu").And.Contain("match music").And.Contain("match end"));

            catalog.Menu = _menu;
            catalog.Match = _match;
            catalog.Victory = _victory;
            catalog.Defeat = _defeat;
            Assert.DoesNotThrow(() => catalog.Validate(), "the results can stand in for the end clip");

            catalog.Victory = null;
            Assert.Throws<CatalogValidationException>(() => catalog.Validate(), "a defeat clip alone leaves the victory silent");

            catalog.MatchEnd = _end;
            Assert.DoesNotThrow(() => catalog.Validate());
        }

        [Test]
        public void ValidateNamesAnUnnamedCatalog()
        {
            var catalog = Catalog();
            catalog.name = string.Empty;

            var e = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(e.Message, Does.Contain("(unnamed music catalog)"));
        }

        [Test]
        public void LoadPrefersTheGameContentOverResources()
        {
            var fromContent = Catalog();
            var fromResources = Catalog();
            var asked = new List<string>();

            var loaded = MusicCatalog.Load(() => fromContent, path =>
            {
                asked.Add(path);
                return fromResources;
            });

            Assert.That(loaded, Is.SameAs(fromContent));
            Assert.That(asked, Is.Empty, "Resources is not read when the game has a catalog");
        }

        [Test]
        public void LoadReadsTheResourcePathWhenTheGameContentIsEmpty()
        {
            var fromResources = Catalog();
            var asked = new List<string>();

            var loaded = MusicCatalog.Load(() => null, path =>
            {
                asked.Add(path);
                return fromResources;
            });

            Assert.That(loaded, Is.SameAs(fromResources));
            Assert.That(asked, Is.EqualTo(new[] { "Presentation/MusicCatalog" }));
            Assert.That(MusicCatalog.Load(() => null, _ => null), Is.Null);
        }

        [Test]
        public void LoadRejectsAMissingContentSource()
        {
            Assert.Throws<ArgumentNullException>(() => MusicCatalog.Load(null));
            Assert.Throws<ArgumentNullException>(() => MusicCatalog.Load(() => null, null));
        }

        private MusicCatalog Catalog()
        {
            return Track(ScriptableObject.CreateInstance<MusicCatalog>());
        }

        private AudioClip Clip(string clipName)
        {
            return Track(AudioClip.Create("MusicCatalogTests." + clipName, 441, 1, 44100, false));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
