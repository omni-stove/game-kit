using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SceneTableTests
    {
        private const string _arenaPath = "Assets/Game/Maps/Arena/ArenaNight.unity";
        private const string _netTestPath = "Assets/Game/Maps/NetTest.unity";

        private static readonly SceneTransitionSpec _table = new SceneTransitionSpec(scenes: new[]
        {
            new SceneEntry("NetArena01", _arenaPath),
            new SceneEntry(MenuRoute.NetSceneId, _netTestPath),
            new SceneEntry(MenuRoute.MainMenuSceneId, "Assets/Game/Front/MainMenu.unity"),
        });

        [Test]
        public void TheServersMapIdIsLookedUpInTheTable()
        {
            Assert.That(_table.Find("NetArena01").ScenePath, Is.EqualTo(_arenaPath), "the map id need not match the scene's file name");
            Assert.That(_table.Find(MenuRoute.NetSceneId).ScenePath, Is.EqualTo(_netTestPath));
        }

        [Test]
        public void AMapIdMissingFromTheTableIsNotGuessedFromTheSceneName()
        {
            Assert.That(_table.Find("ArenaNight"), Is.Null, "the scene's file name is not an id");
            Assert.That(_table.Find("netarena01"), Is.Null, "ids are matched exactly");
        }

        [Test]
        public void TheIdOfAScenePathIsFoundByThePathOnly()
        {
            Assert.That(SceneTable.IdOfPath(_table, _arenaPath), Is.EqualTo("NetArena01"));
            Assert.That(SceneTable.IdOfPath(_table, "Assets\\Game\\Maps\\Arena\\ArenaNight.unity"), Is.EqualTo("NetArena01"), "separators are unified");
            Assert.That(SceneTable.IdOfPath(_table, "Assets/Other/ArenaNight.unity"), Is.Null, "the same file name elsewhere is another scene");
            Assert.That(SceneTable.IdOfPath(_table, "assets/game/maps/arena/arenanight.unity"), Is.Null, "paths are matched with their case");
            Assert.That(SceneTable.IdOfPath(_table, "ArenaNight"), Is.Null, "a scene name is not a path");
            Assert.That(SceneTable.IdOfPath(_table, ""), Is.Null);
            Assert.That(SceneTable.IdOfPath(_table, null), Is.Null);
        }

        [Test]
        public void IsSceneComparesThePathOfTheId()
        {
            Assert.That(SceneTable.IsScene(_table, "NetArena01", _arenaPath), Is.True);
            Assert.That(SceneTable.IsScene(_table, "NetArena01", _netTestPath), Is.False);
            Assert.That(SceneTable.IsScene(_table, "Missing", _arenaPath), Is.False);
            Assert.That(SceneTable.IsScene(_table, null, _arenaPath), Is.False);
            Assert.That(SceneTable.IsScene(_table, "NetArena01", null), Is.False);
        }

        [Test]
        public void IdsListTheTableInOrder()
        {
            Assert.That(SceneTable.Ids(_table), Is.EqualTo(new[] { "NetArena01", MenuRoute.NetSceneId, MenuRoute.MainMenuSceneId }));
            Assert.That(SceneTable.Ids(SceneTransitionSpec.Default), Is.Empty);
        }

        [Test]
        public void TheLookupsNeedATable()
        {
            Assert.Throws<ArgumentNullException>(() => SceneTable.IdOfPath(null, _arenaPath));
            Assert.Throws<ArgumentNullException>(() => SceneTable.IsScene(null, "NetArena01", _arenaPath));
            Assert.Throws<ArgumentNullException>(() => SceneTable.Ids(null));
        }

        [Test]
        public void SamePathUnifiesSeparatorsAndKeepsCase()
        {
            Assert.That(SceneTable.SamePath("Assets/A/B.unity", "Assets\\A\\B.unity"), Is.True);
            Assert.That(SceneTable.SamePath("Assets/A/B.unity", "Assets/a/B.unity"), Is.False);
            Assert.That(SceneTable.SamePath(null, "Assets/A/B.unity"), Is.False);
        }
    }
}
