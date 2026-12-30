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
            Assert.That(catalog.MixBars, Is.EqualTo(4));
            Assert.That(catalog.MaxTempoShiftPercent, Is.EqualTo(6f));
            Assert.That(catalog.LowCutHz, Is.EqualTo(250f));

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
        public void OnlyTheEndMusicSkipsTheSeamByDefault()
        {
            var catalog = Catalog();

            Assert.That(catalog.MaxSeamWaitSeconds, Is.EqualTo(10f));
            Assert.That(catalog.WaitsForSeam(MusicCue.Menu), Is.True);
            Assert.That(catalog.WaitsForSeam(MusicCue.Match), Is.True);
            Assert.That(catalog.WaitsForSeam(MusicCue.Victory), Is.False);
            Assert.That(catalog.WaitsForSeam(MusicCue.Defeat), Is.False);
            Assert.That(catalog.WaitsForSeam(MusicCue.MatchEnd), Is.False);

            catalog.WaitAtMatchEnd = true;
            Assert.That(catalog.WaitsForSeam(MusicCue.Defeat), Is.True);
        }

        [Test]
        public void ATimingIsFoundByItsClipAndFillsInTheDefaults()
        {
            var catalog = Catalog();
            var timing = new MusicTiming { Clip = _menu, Bpm = 120f };
            catalog.Timings = new[] { timing };

            Assert.That(catalog.TimingFor(_menu), Is.SameAs(timing));
            Assert.That(catalog.TimingFor(_match), Is.Null);
            Assert.That(catalog.TimingFor(null), Is.Null);
            Assert.That(timing.TryBuild(out var seams, out _), Is.True);
            Assert.That(seams.EveryBars, Is.EqualTo(4));
            Assert.That(seams.Tempo.BeatsPerBarAt(0.0), Is.EqualTo(4));
        }

        [Test]
        public void ValidateNamesEveryBrokenTiming()
        {
            var catalog = Catalog();
            catalog.Menu = _menu;
            catalog.Match = _match;
            catalog.MatchEnd = _end;
            catalog.Timings = new[] { new MusicTiming { Clip = _menu, Bpm = 120f }, new MusicTiming { Clip = _match } };
            Assert.DoesNotThrow(() => catalog.Validate(), "a timing without a BPM only means a fade");

            catalog.Timings = new[]
            {
                new MusicTiming { Clip = _menu, Bpm = 120f },
                new MusicTiming { Clip = _menu, Bpm = 120f },
                new MusicTiming { Bpm = 120f },
                new MusicTiming { Clip = _match, Bpm = -1f },
            };
            var e = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(e.Message, Does.Contain("timing 1 repeats").And.Contain("timing 2 has no clip").And.Contain("timing 3").And.Contain("bpm"));
        }

        [Test]
        public void AnAreaReplacesOnlyTheMatchMusic()
        {
            var catalog = Catalog();
            catalog.Menu = _menu;
            catalog.Match = _match;
            catalog.Areas = new[] { new LookEntry<AudioClip>("area.town", _victory), new LookEntry<AudioClip>("area.quiet", null) };

            Assert.That(catalog.AreaSettleSeconds, Is.EqualTo(2f));
            Assert.That(catalog.ClipFor(MusicCue.Match, "area.town"), Is.SameAs(_victory));
            Assert.That(catalog.ClipFor(MusicCue.Match, "area.quiet"), Is.SameAs(_match));
            Assert.That(catalog.ClipFor(MusicCue.Match, "area.unknown"), Is.SameAs(_match));
            Assert.That(catalog.ClipFor(MusicCue.Match, string.Empty), Is.SameAs(_match));
            Assert.That(catalog.ClipFor(MusicCue.Menu, "area.town"), Is.SameAs(_menu));
        }

        [Test]
        public void ValidateNamesEveryBrokenArea()
        {
            var catalog = Catalog();
            catalog.Menu = _menu;
            catalog.Match = _match;
            catalog.MatchEnd = _end;
            catalog.Areas = new[] { new LookEntry<AudioClip>("area.town", _match) };
            Assert.DoesNotThrow(() => catalog.Validate());

            catalog.Areas = new[]
            {
                new LookEntry<AudioClip>("area.town", _match),
                new LookEntry<AudioClip>("area.town", _match),
                new LookEntry<AudioClip>(" area.cave", _match),
                new LookEntry<AudioClip>("area.sea", null),
            };
            var e = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(e.Message, Does.Contain("area 1 repeats").And.Contain("area 2 has an empty id or spaces").And.Contain("area 3 ('area.sea') has no clip"));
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
