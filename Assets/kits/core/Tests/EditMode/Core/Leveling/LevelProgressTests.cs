using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LevelProgressTests
    {
        private static readonly int[] _table = { 100, 200, 300 };
        private static readonly float[] _hpGains = { 5f, 6f, 7f };
        private static readonly float[] _attackGains = { 2f };

        [Test]
        public void EnoughExperienceRaisesTwoLevelsAtOnce()
        {
            var progress = new LevelProgress(LevelCurveSpec.Default);
            var changes = new List<string>();
            progress.LevelChanged += (from, to) => changes.Add(from + ">" + to);

            // 既定の式は 10 × レベル^2 なので、2 レベルまで 10、3 レベルまで 10 + 40 = 50 要る。
            var gained = progress.AddExperience(50);

            Assert.That(gained, Is.EqualTo(2));
            Assert.That(progress.Level, Is.EqualTo(3));
            Assert.That(progress.Experience, Is.EqualTo(50L));
            Assert.That(progress.ExperienceToNextLevel, Is.EqualTo(90L));
            Assert.That(changes, Is.EqualTo(new List<string> { "1>3" }));
        }

        [Test]
        public void ExperienceShortOfTheNextLevelRaisesNothing()
        {
            var progress = new LevelProgress(LevelCurveSpec.Default);

            Assert.That(progress.AddExperience(9), Is.EqualTo(0));
            Assert.That(progress.Level, Is.EqualTo(1));
            Assert.That(progress.ExperienceToNextLevel, Is.EqualTo(1L));
            Assert.That(progress.AddExperience(1), Is.EqualTo(1));
            Assert.That(progress.Level, Is.EqualTo(2));
            Assert.That(progress.AddExperience(0), Is.EqualTo(0));
        }

        [Test]
        public void ExperienceStopsAtTheMaxLevel()
        {
            var progress = new LevelProgress(new LevelCurveSpec(maxLevel: 4, experienceTable: _table));

            Assert.That(progress.AddExperience(10000), Is.EqualTo(3));
            Assert.That(progress.Level, Is.EqualTo(4));
            Assert.That(progress.IsMaxLevel, Is.True);
            Assert.That(progress.Experience, Is.EqualTo(600L));
            Assert.That(progress.ExperienceToNextLevel, Is.EqualTo(0L));

            Assert.That(progress.AddExperience(long.MaxValue), Is.EqualTo(0));
            Assert.That(progress.Experience, Is.EqualTo(600L));
        }

        [Test]
        public void SavedExperienceIsReadBack()
        {
            var curve = new LevelCurveSpec(maxLevel: 4, experienceTable: _table);

            Assert.That(new LevelProgress(curve, 299).Level, Is.EqualTo(2));
            Assert.That(new LevelProgress(curve, 300).Level, Is.EqualTo(3));

            var beyond = new LevelProgress(curve, 5000);
            Assert.That(beyond.Level, Is.EqualTo(4));
            Assert.That(beyond.Experience, Is.EqualTo(600L));
        }

        [Test]
        public void GrowthIsAddedToTheBaseValuesOnLevelUp()
        {
            var curve = GrowthCurve();
            var stats = new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("hp", 20f), new StatSpec("attack", 3f) }));
            stats.Apply(new StatModifier("attack", "sword", StatModifierKind.Flat, 4f));
            var progress = new LevelProgress(curve);
            progress.LevelChanged += (from, to) => LevelGrowth.Apply(curve, stats, from, to);

            progress.AddExperience(300);

            // hp は 3 レベルまでに 5 + 6、attack は毎レベル 2 伸びる。剣の補正は基礎とは別に残る。
            Assert.That(stats.BaseValue("hp"), Is.EqualTo(31f));
            Assert.That(stats.BaseValue("attack"), Is.EqualTo(7f));
            Assert.That(stats.Value("attack"), Is.EqualTo(11f));

            progress.AddExperience(300);

            Assert.That(stats.BaseValue("hp"), Is.EqualTo(38f));
            Assert.That(stats.BaseValue("attack"), Is.EqualTo(9f));
        }

        [Test]
        public void GrowthOfAnUnknownStatChangesNothing()
        {
            var curve = GrowthCurve();
            var stats = new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec("hp", 20f) }));

            Assert.Throws<ArgumentException>(() => LevelGrowth.Apply(curve, stats, 1, 3));
            Assert.That(stats.BaseValue("hp"), Is.EqualTo(20f));
        }

        [Test]
        public void BadAmountsAreRefused()
        {
            var progress = new LevelProgress(LevelCurveSpec.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => progress.AddExperience(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelProgress(LevelCurveSpec.Default, -1));
            Assert.Throws<ArgumentNullException>(() => new LevelProgress(null));
            Assert.Throws<ArgumentNullException>(() => LevelGrowth.Apply(null, new StatSheet(StatSheetSpec.Default), 1, 2));
            Assert.Throws<ArgumentNullException>(() => LevelGrowth.Apply(LevelCurveSpec.Default, null, 1, 2));
        }

        private static LevelCurveSpec GrowthCurve()
        {
            return new LevelCurveSpec(
                maxLevel: 4,
                experienceTable: _table,
                growth: new[]
                {
                    new LevelGrowthSpec("hp", _hpGains),
                    new LevelGrowthSpec("attack", _attackGains),
                });
        }
    }
}
