using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HudNoticeTests
    {
        [Test]
        public void DefaultIsNone()
        {
            Assert.That(default(HudNotice).IsNone, Is.True);
            Assert.That(HudNotice.None, Is.EqualTo(default(HudNotice)));
            Assert.That(HudNotice.CheckpointSaved.IsNone, Is.False);
        }

        [Test]
        public void NoticesAreEqualByKindSecondsAndPercent()
        {
            var three = HudNotice.Respawn(3);
            var alsoThree = HudNotice.Respawn(3);
            Assert.That(three, Is.EqualTo(alsoThree));
            Assert.That(three.GetHashCode(), Is.EqualTo(alsoThree.GetHashCode()));
            Assert.That(HudNotice.Respawn(3), Is.Not.EqualTo(HudNotice.Respawn(2)));
            Assert.That(HudNotice.Respawn(3), Is.Not.EqualTo(HudNotice.NextMatch(3)));
            Assert.That(HudNotice.Downed(5, 40), Is.Not.EqualTo(HudNotice.Downed(5, 0)));
        }

        // 状態異常の Id はキットのデータ (Shooter.Core.StatusEffectKinds など) が決めるので、core のテストでは Id の文字列をそのまま使う
        private const string _burn = "burn";

        [Test]
        public void StatusEffectNoticesAreEqualByKindAndSeconds()
        {
            var burning = HudNotice.StatusEffect(_burn, 3);
            Assert.That(burning.Kind, Is.EqualTo(HudNoticeKinds.StatusEffect));
            Assert.That(burning.KindId, Is.EqualTo(_burn));
            Assert.That(burning, Is.EqualTo(HudNotice.StatusEffect(_burn, 3)));
            Assert.That(burning.GetHashCode(), Is.EqualTo(HudNotice.StatusEffect(_burn, 3).GetHashCode()));
            Assert.That(burning, Is.Not.EqualTo(HudNotice.StatusEffect("blind", 3)));
            Assert.That(burning, Is.Not.EqualTo(HudNotice.StatusEffect(_burn, 2)));
            Assert.That(HudNotice.SpawnProtected(3).KindId, Is.Empty);
            Assert.Throws<ArgumentException>(() => HudNotice.StatusEffect(string.Empty, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.StatusEffect(_burn, -1));
        }

        private static readonly string[] _expectedNames =
        {
            "None", "CheckpointSaved", "CheckpointRestart", "NextMatch", "IdleWarning",
            "Downed", "Respawn", "NoRespawnUntilNextMatch", "SpawnProtected", "StatusEffect",
        };

        [Test]
        public void KindsAreTheKeysInTheOrderOfTheOldEnum()
        {
            Assert.That(HudNoticeKinds.Names, Is.EqualTo(_expectedNames));
            Assert.That(HudNoticeKinds.IsKnown(HudNoticeKinds.Respawn), Is.True);
            Assert.That(HudNoticeKinds.IsKnown("respawn"), Is.False, "keys are compared ordinally");
            Assert.That(HudNoticeKinds.IsKnown(null), Is.False);
        }

        [Test]
        public void EachFactoryCarriesItsKindKey()
        {
            Assert.That(default(HudNotice).Kind, Is.EqualTo(HudNoticeKinds.None));
            Assert.That(HudNotice.CheckpointSaved.Kind, Is.EqualTo(HudNoticeKinds.CheckpointSaved));
            Assert.That(HudNotice.CheckpointRestart(2).Kind, Is.EqualTo(HudNoticeKinds.CheckpointRestart));
            Assert.That(HudNotice.NextMatch(2).Kind, Is.EqualTo(HudNoticeKinds.NextMatch));
            Assert.That(HudNotice.IdleWarning(2).Kind, Is.EqualTo(HudNoticeKinds.IdleWarning));
            Assert.That(HudNotice.Downed(2, 10).Kind, Is.EqualTo(HudNoticeKinds.Downed));
            Assert.That(HudNotice.Respawn(2).Kind, Is.EqualTo(HudNoticeKinds.Respawn));
            Assert.That(HudNotice.NoRespawnUntilNextMatch.Kind, Is.EqualTo(HudNoticeKinds.NoRespawnUntilNextMatch));
            Assert.That(HudNotice.SpawnProtected(2).Kind, Is.EqualTo(HudNoticeKinds.SpawnProtected));
            Assert.That(HudNotice.Respawn(3).ToString(), Is.EqualTo("Respawn 3s"));
        }

        // ゲームが足す種類はキットが知らないキーなので、core のテストでは文字列をそのまま使う
        private const string _gameKind = "ammoLow";

        [Test]
        public void AGameKindIsANoticeEqualByKeyAndSeconds()
        {
            var notice = HudNotice.Of(_gameKind, 2);

            Assert.That(notice.Kind, Is.EqualTo(_gameKind));
            Assert.That(notice.Seconds, Is.EqualTo(2));
            Assert.That(notice.IsNone, Is.False);
            Assert.That(notice.KindId, Is.Empty);
            Assert.That(notice, Is.EqualTo(HudNotice.Of(_gameKind, 2)));
            Assert.That(notice.GetHashCode(), Is.EqualTo(HudNotice.Of(_gameKind, 2).GetHashCode()));
            Assert.That(notice, Is.Not.EqualTo(HudNotice.Of(_gameKind, 1)));
            Assert.That(notice, Is.Not.EqualTo(HudNotice.Of("AmmoLow", 2)));
            Assert.That(HudNotice.Of(_gameKind).Seconds, Is.EqualTo(0));
            Assert.That(notice.ToString(), Is.EqualTo("ammoLow 2s"));
        }

        [Test]
        public void AGameKindRejectsEmptyCoreKeysAndNegativeSeconds()
        {
            Assert.Throws<ArgumentException>(() => HudNotice.Of(null));
            Assert.Throws<ArgumentException>(() => HudNotice.Of(string.Empty));
            Assert.Throws<ArgumentException>(() => HudNotice.Of(" "));
            Assert.Throws<ArgumentException>(() => HudNotice.Of(HudNoticeKinds.None));
            Assert.Throws<ArgumentException>(() => HudNotice.Of(HudNoticeKinds.Respawn, 3));
            Assert.Throws<ArgumentException>(() => HudNotice.Of(HudNoticeKinds.StatusEffect, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.Of(_gameKind, -1));
        }

        [Test]
        public void ForRespawnFollowsTheRespawnMode()
        {
            Assert.That(HudNotice.ForRespawn(RespawnMode.Individual, 4), Is.EqualTo(HudNotice.Respawn(4)));
            Assert.That(HudNotice.ForRespawn(RespawnMode.Wave, 7), Is.EqualTo(HudNotice.Respawn(7)));
            Assert.That(HudNotice.ForRespawn(RespawnMode.None, 3), Is.EqualTo(HudNotice.NoRespawnUntilNextMatch), "None ignores the seconds");
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.ForRespawn((RespawnMode)99, 0));
        }

        [Test]
        public void RejectsNegativeSecondsAndPercentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.CheckpointRestart(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.NextMatch(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.IdleWarning(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.SpawnProtected(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.ForRespawn(RespawnMode.Wave, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.Downed(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.Downed(1, 101));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudNotice.Downed(1, -1));
        }
    }
}
