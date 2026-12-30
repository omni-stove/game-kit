using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] MusicTypes =
        {
            typeof(MusicCatalog),
            typeof(MusicPlayback),
            typeof(MusicPlaybackLog),
            typeof(MusicTiming),
            typeof(MusicAreaZone),
            typeof(MusicAreaFollower),
            typeof(CatalogValidationException),
        };

        // シューターのキットから移した Demo のアセットとログを、そのまま読めて同じ行で探せるようにしておく。
        [Test]
        public void MusicKeepsItsPlaceAndTagFromTheShooterKit()
        {
            Assert.That(MusicCatalog.ResourcePath, Is.EqualTo("Presentation/MusicCatalog"));
            Assert.That(MusicPlaybackLog.Tag, Is.EqualTo("[Music]"));
        }

        // 場面の決め方はゲームが持つので、再生の側はシーンやモードの状態を読まず、Play で受けるだけにしておく。
        [Test]
        public void MusicPlaybackTakesTheCueFromTheGame()
        {
            var play = typeof(MusicPlayback).GetMethod(nameof(MusicPlayback.Play), BindingFlags.Public | BindingFlags.Instance);

            Assert.That(play, Is.Not.Null);
            Assert.That(play.GetParameters().Select(p => p.ParameterType), Is.EqualTo(new[] { typeof(GameKit.Core.MusicCue) }));
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(MusicPlayback)), Is.True);
        }

        [Test]
        public void TheMusicCatalogIsMadeFromTheGameKitMenu()
        {
            var menu = typeof(MusicCatalog).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.menuName, Does.StartWith("GameKit/"));
            Assert.That(menu.fileName, Is.EqualTo("MusicCatalog"));
        }
    }
}
