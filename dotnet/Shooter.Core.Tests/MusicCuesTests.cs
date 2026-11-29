using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class MusicCuesTests
    {
        // メニューのシーンにいる間は、前の試合の状態が残っていてもメニューの曲
        [Test]
        public void TheMenuWinsOverAnyModeStatus()
        {
            Assert.That(MusicCues.Pick(true, null), Is.EqualTo(MusicCue.Menu));
            Assert.That(MusicCues.Pick(true, Status(false, Side.Alpha, null)), Is.EqualTo(MusicCue.Menu));
            Assert.That(MusicCues.Pick(true, Status(true, Side.Alpha, Side.Alpha)), Is.EqualTo(MusicCue.Menu));
        }

        // メニューの外で、モードが無い (射撃場など) か試合が進んでいる間は試合の曲
        [Test]
        public void OutsideTheMenuItIsTheMatchUntilTheModeEnds()
        {
            Assert.That(MusicCues.Pick(false, null), Is.EqualTo(MusicCue.Match));
            Assert.That(MusicCues.Pick(false, Status(false, Side.Bravo, null)), Is.EqualTo(MusicCue.Match));
            Assert.That(MusicCues.Pick(false, Status(false, null, null)), Is.EqualTo(MusicCue.Match));
        }

        // 陣営の Id で比べるので、チーム戦でも個人戦 (Id が 2 以上) でも同じ
        [TestCase(0, 0, MusicCue.Victory)]
        [TestCase(1, 1, MusicCue.Victory)]
        [TestCase(0, 1, MusicCue.Defeat)]
        [TestCase(1, 0, MusicCue.Defeat)]
        [TestCase(5, 5, MusicCue.Victory)]
        [TestCase(5, 2, MusicCue.Defeat)]
        public void AnEndedMatchPlaysTheOwnSidesResult(int own, int winner, MusicCue expected)
        {
            Assert.That(MusicCues.Pick(false, Status(true, new Side(own), new Side(winner))), Is.EqualTo(expected));
        }

        // 引き分けや観戦 (自分の陣営が無い) は勝ち負けを言わない
        [Test]
        public void ADrawOrASpectatedEndIsTheNeutralEnd()
        {
            Assert.That(MusicCues.Pick(false, Status(true, Side.Alpha, null)), Is.EqualTo(MusicCue.MatchEnd));
            Assert.That(MusicCues.Pick(false, Status(true, null, Side.Alpha)), Is.EqualTo(MusicCue.MatchEnd));
            Assert.That(MusicCues.Pick(false, Status(true, null, null)), Is.EqualTo(MusicCue.MatchEnd));
        }

        // 試合が終わってまた進み始めたら (再戦・次のラウンド)、試合の曲に戻る
        [Test]
        public void ARestartedMatchGoesBackToTheMatchMusic()
        {
            Assert.That(MusicCues.Pick(false, Status(true, Side.Alpha, Side.Alpha)), Is.EqualTo(MusicCue.Victory));
            Assert.That(MusicCues.Pick(false, Status(false, Side.Alpha, null)), Is.EqualTo(MusicCue.Match));
        }

        private const string _menuPath = "Assets/Game/Scenes/MainMenu.unity";
        private const string _rangePath = "Assets/Game/Scenes/Bootstrap.unity";
        private const string _titlePath = "Assets/Game/Scenes/Front/Title.unity";

        private static readonly SceneTransitionSpec _table = new SceneTransitionSpec(scenes: new[]
        {
            new SceneEntry(MenuRoute.MainMenuSceneId, _menuPath),
            new SceneEntry(MenuRoute.RangeSceneId, _rangePath),
            new SceneEntry("title", _titlePath),
        });

        [Test]
        public void TheMenuSceneIsThePathOfTheConfiguredMainMenuId()
        {
            Assert.That(MusicCues.IsMenuScene(_menuPath, MenuScenes.Default, _table), Is.True);
            Assert.That(MusicCues.IsMenuScene(_rangePath, MenuScenes.Default, _table), Is.False);
            Assert.That(MusicCues.IsMenuScene("Assets/Other/MainMenu.unity", MenuScenes.Default, _table), Is.False,
                "a scene with the same file name elsewhere is not the menu");
            Assert.That(MusicCues.IsMenuScene("MainMenu", MenuScenes.Default, _table), Is.False, "the scene name is not compared");
            Assert.That(MusicCues.IsMenuScene(string.Empty, MenuScenes.Default, _table), Is.False);
            Assert.That(MusicCues.IsMenuScene(null, MenuScenes.Default, _table), Is.False);

            var custom = new MenuScenes("title", null, null);
            Assert.That(MusicCues.IsMenuScene(_titlePath, custom, _table), Is.True);
            Assert.That(MusicCues.IsMenuScene(_menuPath, custom, _table), Is.False, "a game that moves its menu gets menu music there only");
        }

        [Test]
        public void AMenuIdMissingFromTheTableIsNoMenuScene()
        {
            Assert.That(MusicCues.IsMenuScene(_menuPath, MenuScenes.Default, SceneTransitionSpec.Default), Is.False);
        }

        [Test]
        public void TheMenuSceneNeedsTheScenesAndTheTable()
        {
            Assert.Throws<ArgumentNullException>(() => MusicCues.IsMenuScene(_menuPath, null, _table));
            Assert.Throws<ArgumentNullException>(() => MusicCues.IsMenuScene(_menuPath, MenuScenes.Default, null));
        }

        private static ModeStatus Status(bool ended, Side? own, Side? winner)
        {
            return new ModeStatus(60f, Array.Empty<SideScore>(), own, null, ended, winner, null);
        }
    }
}
