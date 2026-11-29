using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 曲の鳴らし方とフェードは GameKit.Runtime の MusicPlaybackTests が確かめる。ここはシューターが場面を決めて渡すところを見る。
    // Edit Mode では Update が回らないので、時間は Tick で進める。
    public sealed class MusicPlayerTests
    {
        private readonly List<Object> _created = new List<Object>();
        private ControlSettings _appliedBefore;
        private MusicCatalog _catalog;
        private AudioClip _menu;
        private AudioClip _match;
        private AudioClip _victory;
        private AudioClip _defeat;
        private AudioClip _end;
        private MusicPlayer _player;

        [SetUp]
        public void SetUp()
        {
            _appliedBefore = AppliedControlSettings.Current;
            AppliedControlSettings.Apply(ControlSettings.Default);
            GameSignals.ModeStatus.Clear();

            _menu = Clip("Menu");
            _match = Clip("Match");
            _victory = Clip("Victory");
            _defeat = Clip("Defeat");
            _end = Clip("End");
            _catalog = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            _catalog.name = "MusicPlayerTests";
            _catalog.Menu = _menu;
            _catalog.Match = _match;
            _catalog.Victory = _victory;
            _catalog.Defeat = _defeat;
            _catalog.MatchEnd = _end;
            _catalog.FadeSeconds = 1f;

            _player = Track(new GameObject("MusicPlayerTests")).AddComponent<MusicPlayer>();
            _player.Playback.Catalog = _catalog;
            _player.Attach();
        }

        [TearDown]
        public void TearDown()
        {
            _player.Detach();
            GameSignals.ModeStatus.Clear();
            GameContent.Use(null);
            AppliedControlSettings.Apply(_appliedBefore);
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
        public void ThePlayerHandsItsCuesToAPlaybackOnTheSameObject()
        {
            var playback = _player.GetComponent<MusicPlayback>();

            Assert.That(playback, Is.Not.Null);
            Assert.That(_player.Playback, Is.SameAs(playback));
            Assert.That(playback.IsAttached, Is.True);
        }

        // メニュー → 試合 → 勝ち → 次の試合 → メニューと場面が移るたびに曲が替わる
        [Test]
        public void EachSceneChangeSwapsTheMusic()
        {
            PlayUntilSteady(true);
            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Menu));
            Assert.That(_player.Playback.Source.clip, Is.SameAs(_menu));

            _player.SetInMenu(false);
            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Match));
            Assert.That(_player.Playback.TargetClip, Is.SameAs(_match));

            GameSignals.ModeStatus.Publish(Status(false, Side.Alpha, null));
            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Match), "a running match keeps the match music");

            GameSignals.ModeStatus.Publish(Status(true, Side.Alpha, Side.Alpha));
            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Victory));
            _player.Playback.Tick(1f);
            _player.Playback.Tick(1f);
            _player.Playback.Tick(1f);
            Assert.That(_player.Playback.Source.clip, Is.SameAs(_victory));

            GameSignals.ModeStatus.Publish(Status(false, Side.Alpha, null));
            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Match), "the next match brings the match music back");

            _player.SetInMenu(true);
            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Menu));
            Assert.That(_player.InMenu, Is.True);
        }

        [Test]
        public void ALostMatchPlaysTheDefeatMusic()
        {
            PlayUntilSteady(false);

            GameSignals.ModeStatus.Publish(Status(true, Side.Alpha, Side.Bravo));

            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Defeat));
            Assert.That(_player.Playback.TargetClip, Is.SameAs(_defeat));
        }

        [Test]
        public void ADrawPlaysTheMatchEndMusic()
        {
            PlayUntilSteady(false);

            GameSignals.ModeStatus.Publish(Status(true, Side.Alpha, null));

            Assert.That(_player.Cue, Is.EqualTo(MusicCue.MatchEnd));
            Assert.That(_player.Playback.TargetClip, Is.SameAs(_end));
        }

        // メニューのシーンでは、前の試合の終わりの状態が残っていてもメニューの曲にする
        [Test]
        public void TheMenuSceneWinsOverAnEndedMatch()
        {
            GameSignals.ModeStatus.Publish(Status(true, Side.Alpha, Side.Alpha));

            _player.SetInMenu(true);

            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Menu));
        }

        [Test]
        public void DetachedPlayersIgnoreTheModeStatus()
        {
            PlayUntilSteady(false);
            _player.Detach();

            GameSignals.ModeStatus.Publish(Status(true, Side.Alpha, Side.Alpha));

            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Match));
            Assert.That(_player.IsAttached, Is.False);
            Assert.That(_player.Playback.IsAttached, Is.False, "the playback stops listening to the settings too");
        }

        [Test]
        public void AttachingAgainPicksUpTheModeStatusThatChangedMeanwhile()
        {
            PlayUntilSteady(false);
            _player.Detach();
            GameSignals.ModeStatus.Publish(Status(true, Side.Alpha, Side.Bravo));

            _player.Attach();
            _player.SetInMenu(false);

            Assert.That(_player.Cue, Is.EqualTo(MusicCue.Defeat));
        }

        [Test]
        public void ThePlaybackReadsTheCatalogFromTheGameContent()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            var fromContent = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            fromContent.Menu = Clip("ContentMenu");
            content.Music = fromContent;
            GameContent.Use(content);

            var player = Track(new GameObject("MusicPlayerTests.Content")).AddComponent<MusicPlayer>();
            try
            {
                player.Attach();
                player.SetInMenu(true);

                Assert.That(player.Playback.Catalog, Is.SameAs(fromContent));
                Assert.That(player.Playback.TargetClip, Is.SameAs(fromContent.Menu));
            }
            finally
            {
                player.Detach();
            }
        }

        [Test]
        public void TheMenuLogLineSaysWhichWayTheSceneChanged()
        {
            Assert.That(MusicPlayerLog.Tag, Is.EqualTo(MusicPlaybackLog.Tag));
            Assert.That(MusicPlayerLog.MenuChanged(true), Is.EqualTo("[Music] entered the main menu scene"));
            Assert.That(MusicPlayerLog.MenuChanged(false), Is.EqualTo("[Music] left the main menu scene"));
        }

        private void PlayUntilSteady(bool inMenu)
        {
            _player.SetInMenu(inMenu);
            _player.Playback.Tick(0f);
            _player.Playback.Tick(10f);
            Assert.That(_player.Playback.Level, Is.EqualTo(1f));
        }

        private static ModeStatus Status(bool ended, Side? own, Side? winner)
        {
            return new ModeStatus(30f, Array.Empty<SideScore>(), own, null, ended, winner, null);
        }

        private AudioClip Clip(string clipName)
        {
            return Track(AudioClip.Create("MusicPlayerTests." + clipName, 441, 1, 44100, false));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
