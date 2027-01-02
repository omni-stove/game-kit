using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] MusicDuckTypes =
        {
            typeof(MusicSpeechDucker),
        };

        // リズムゲームの曲は SongClock が鳴らし、下げると判定の耳当てがずれるので、声で下げる部品は MusicPlayback だけを相手にする。
        [Test]
        public void TheSpeechDuckerOnlyTouchesTheMusicPlayback()
        {
            const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var fieldTypes = typeof(MusicSpeechDucker).GetFields(members).Select(field => field.FieldType).ToArray();

            Assert.That(fieldTypes, Has.Member(typeof(MusicPlayback)));
            Assert.That(fieldTypes.Select(type => type.Name), Has.None.EqualTo("SongClock"));
            Assert.That(fieldTypes.Select(type => type.Namespace ?? string.Empty), Has.None.StartsWith("UnityEngine.UI"));
        }
    }
}
