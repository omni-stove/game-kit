using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class KillStatSpecTests
    {
        private const string _source = "kill-stats.json";

        private static readonly string[] _knifeOnly = { "knife" };
        private static readonly string[] _axeAndKnife = { "axe", "knife" };
        private static readonly string[] _headshotsOnly = { ShooterStats.Headshots };
        private static readonly string[] _meleeKillsOnly = { ShooterStats.MeleeKills };
        private static readonly string[] _headshotsAndMeleeKills = { ShooterStats.Headshots, ShooterStats.MeleeKills };
        private static readonly string[] _headshotOnly = { KillTags.Headshot };
        private static readonly string[] _expectedItemNames = { "meleeWeaponIds" };
        private static readonly string[] _blankId = { " " };
        private static readonly string[] _paddedAxe = { " axe " };

        [Test]
        public void TheStatAndTagKeysKeepTheirIds()
        {
            Assert.That(ShooterStats.Headshots, Is.EqualTo("headshots"));
            Assert.That(ShooterStats.MeleeKills, Is.EqualTo("melee-kills"));
            Assert.That(ShooterStats.Names, Is.EqualTo(_headshotsAndMeleeKills));
            Assert.That(KillTags.Headshot, Is.EqualTo("headshot"));
            Assert.That(KillTags.Names, Is.EqualTo(_headshotOnly));
        }

        [Test]
        public void TheShooterStatsAreNotTheStatsTheProfileKeepsAsItems()
        {
            foreach (var stat in ShooterStats.Names)
            {
                Assert.That(PlayerStat.IsBuiltIn(stat), Is.False, stat);
            }
        }

        [Test]
        public void KeysAreComparedExactly()
        {
            Assert.That(ShooterStats.IsKnown("headshots"), Is.True);
            Assert.That(ShooterStats.IsKnown("Headshots"), Is.False);
            Assert.That(ShooterStats.IsKnown(null), Is.False);
            Assert.That(ShooterStats.Is(ShooterStats.MeleeKills, "melee-kills"), Is.True);
            Assert.That(ShooterStats.Is(ShooterStats.MeleeKills, "meleeKills"), Is.False);
            Assert.That(KillTags.IsKnown("headshot"), Is.True);
            Assert.That(KillTags.IsKnown("headshots"), Is.False);
            Assert.That(KillTags.Is(null, KillTags.Headshot), Is.False);
        }

        [Test]
        public void AHeadshotKillCarriesTheHeadshotTag()
        {
            Assert.That(KillTags.Of(new KillFeedEntry(1, 2, "rifle", true, false)), Is.EqualTo(_headshotOnly));
            Assert.That(KillTags.Of(new KillFeedEntry(1, 2, "rifle", false, false)), Is.Empty);
            Assert.That(KillTags.Of(default(KillFeedEntry)), Is.Empty);
        }

        [Test]
        public void AKillCountsTheHeadshotAndTheMeleeWeapon()
        {
            var spec = KillStatSpec.Default;

            Assert.That(spec.StatsOf(new KillFeedEntry(1, 2, "rifle", true, false)), Is.EqualTo(_headshotsOnly));
            Assert.That(spec.StatsOf(new KillFeedEntry(1, 2, "knife", false, false)), Is.EqualTo(_meleeKillsOnly));
            Assert.That(spec.StatsOf(new KillFeedEntry(1, 2, "knife", true, false)), Is.EqualTo(_headshotsAndMeleeKills));
            Assert.That(spec.StatsOf(new KillFeedEntry(1, 2, "rifle", false, false)), Is.Empty);
            Assert.That(spec.StatsOf(default(KillFeedEntry)), Is.Empty);
        }

        [Test]
        public void TheMeleeWeaponsComeFromTheSpec()
        {
            var spec = new KillStatSpec(_paddedAxe);

            Assert.That(spec.IsMelee("axe"), Is.True);
            Assert.That(spec.IsMelee("knife"), Is.False);
            Assert.That(spec.IsMelee(null), Is.False);
            Assert.That(spec.StatsOf(new KillFeedEntry(1, 2, "axe", false, false)), Is.EqualTo(_meleeKillsOnly));
            Assert.That(new KillStatSpec(Array.Empty<string>()).StatsOf(new KillFeedEntry(1, 2, "knife", false, false)), Is.Empty);
            Assert.Throws<ArgumentException>(() => new KillStatSpec(_blankId));
        }

        [Test]
        public void TheJsonReadsTheMeleeWeaponIds()
        {
            Assert.That(KillStatJson.Parse("{\"meleeWeaponIds\": [\" axe \", \"knife\"]}", _source).MeleeWeaponIds, Is.EqualTo(_axeAndKnife));
            Assert.That(KillStatJson.Parse("{}", _source).MeleeWeaponIds, Is.EqualTo(_knifeOnly));
            Assert.That(KillStatJson.Parse("{\"meleeWeaponIds\": []}", _source).MeleeWeaponIds, Is.Empty);
            Assert.That(KillStatJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(KillStatJson.ResourcePath, Is.EqualTo("Tuning/kill-stats"));
        }

        [Test]
        public void ABadMeleeWeaponIdNamesItsItem()
        {
            var blank = Reject("{\"meleeWeaponIds\": [\" \"]}");
            var notText = Reject("{\"meleeWeaponIds\": [1]}");
            var unknown = Reject("{\"headshots\": true}");

            Assert.That(blank.Item, Is.EqualTo("meleeWeaponIds"));
            Assert.That(notText.Item, Is.EqualTo("meleeWeaponIds[0]"));
            Assert.That(unknown.Item, Is.EqualTo("headshots"));
        }

        [Test]
        public void TheLogLineShowsTheMeleeWeapons()
        {
            Assert.That(KillStatLog.Configured(KillStatSpec.Default), Is.EqualTo("[Achievement] kill stats melee=knife"));
            Assert.Throws<ArgumentNullException>(() => KillStatLog.Configured(null));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => KillStatJson.Parse(json, _source));
        }
    }
}
