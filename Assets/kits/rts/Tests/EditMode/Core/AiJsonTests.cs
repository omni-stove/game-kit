using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class AiJsonTests
    {
        [Test]
        public void TheShippedAiMatchesTheDefaults()
        {
            var spec = AiJson.Parse(Shipped(), "ai.json", UnitSpec.Defaults, BuildingSpec.Defaults);
            var expected = AiSpec.Default;

            Assert.That(spec, Is.Not.SameAs(expected));
            Assert.That(spec.DefaultDifficulty, Is.EqualTo(expected.DefaultDifficulty));
            Assert.That(spec.Difficulties.Items.Select(Describe), Is.EqualTo(expected.Difficulties.Items.Select(Describe)));
        }

        [Test]
        public void TheDefaultsFitTheDefaultContent()
        {
            Assert.That(AiCheck.Find(AiSpec.Default, UnitSpec.Defaults, BuildingSpec.Defaults), Is.Null);
            foreach (var difficulty in AiSpec.Default.Difficulties.Items)
            {
                Assert.That(AiCheck.Find(difficulty, UnitSpec.Defaults, BuildingSpec.Defaults, RtsEconomySpec.Default), Is.Null, difficulty.Id);
            }
        }

        [Test]
        public void FindWithoutAnIdGivesTheDefaultDifficulty()
        {
            Assert.That(AiSpec.Default.Find().Id, Is.EqualTo(AiSpec.NormalId));
            Assert.That(AiSpec.Default.Find(AiSpec.HardId).Id, Is.EqualTo(AiSpec.HardId));
        }

        [Test]
        public void ParseReadsEveryItem()
        {
            var spec = Parse(
                "{ 'defaultDifficultyId': 'rush', 'difficulties': [ { 'id': 'rush', 'nameKey': 'ai.rush', 'reactionSeconds': 0.25, "
                + "'buildOrder': [ 'barracks', 'barracks', 'headquarters' ], 'unitMix': [ { 'unitId': 'soldier', 'weight': 4 }, { 'unitId': 'worker' } ], "
                + "'scoutUnitId': 'worker', 'scoutSeconds': 5, 'attackArmySize': 2, 'attackIntervalSeconds': 20, 'attackTarget': 'nearest', "
                + "'retreatHealth': 0.4, 'defendRadius': 6, 'rallyDistance': 2, 'sameSpotDistance': 1.5 } ] }");

            Assert.That(spec.DefaultDifficulty, Is.EqualTo("rush"));
            Assert.That(Describe(spec.Find()), Is.EqualTo("rush ai.rush 0.25 barracks,barracks,headquarters soldier=4,worker=1 worker 5 2 20 Nearest 0.4 6 2 1.5"));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var calm = Parse("{ 'defaultDifficultyId': 'calm', 'difficulties': [ { 'id': 'calm', 'buildOrder': [], 'unitMix': [], 'scoutUnitId': '' } ] }").Find();

            Assert.That(calm.Id, Is.EqualTo("calm"));
            Assert.That(calm.BuildOrder, Is.Empty);
            Assert.That(calm.UnitMix, Is.Empty);
            Assert.That(calm.ScoutUnitId, Is.Empty, "an empty scout means no scouting");
            Assert.That(calm.ReactionSeconds, Is.EqualTo(AiDifficultySpec.DefaultReactionSeconds));
            Assert.That(calm.AttackTarget, Is.EqualTo(AiDifficultySpec.DefaultAttackTarget));
            Assert.That(calm.SameSpotDistance, Is.EqualTo(AiDifficultySpec.DefaultSameSpotDistance));
            Assert.That(Parse("{ }").Difficulties, Is.SameAs(AiSpec.DefaultDifficulties));
        }

        [Test]
        public void UnknownIdsAreRejectedWhereTheyAreWritten()
        {
            Assert.That(
                Rejected("{ 'defaultDifficultyId': 'x', 'difficulties': [ { 'id': 'x', 'buildOrder': [ 'tower' ] } ] }").Item,
                Is.EqualTo("difficulties[0].buildOrder[0]"));
            Assert.That(
                Rejected("{ 'defaultDifficultyId': 'x', 'difficulties': [ { 'id': 'x', 'unitMix': [ { 'unitId': 'ghost' } ] } ] }").Item,
                Is.EqualTo("difficulties[0].unitMix[0].unitId"));
            Assert.That(
                Rejected("{ 'defaultDifficultyId': 'x', 'difficulties': [ { 'id': 'x', 'scoutUnitId': 'ghost' } ] }").Item,
                Is.EqualTo("difficulties[0].scoutUnitId"));
            Assert.That(Rejected("{ 'defaultDifficultyId': 'brutal' }").Item, Is.EqualTo("defaultDifficultyId"));
        }

        [Test]
        public void BadValuesAreRejectedWhereTheyAreWritten()
        {
            Assert.That(Rejected("{ 'difficulties': [ { 'id': 'x', 'reactionSeconds': 0 } ] }").Item, Is.EqualTo("difficulties[0].reactionSeconds"));
            Assert.That(Rejected("{ 'difficulties': [ { 'id': 'x', 'retreatHealth': 1.5 } ] }").Item, Is.EqualTo("difficulties[0].retreatHealth"));
            Assert.That(Rejected("{ 'difficulties': [ { 'id': 'x', 'attackArmySize': 0 } ] }").Item, Is.EqualTo("difficulties[0].attackArmySize"));
            Assert.That(Rejected("{ 'difficulties': [ { 'id': 'x', 'sameSpotDistance': -1 } ] }").Item, Is.EqualTo("difficulties[0].sameSpotDistance"));
            Assert.That(Rejected("{ 'difficulties': [ { 'id': 'x', 'attackTarget': 'flank' } ] }").Item, Is.EqualTo("difficulties[0].attackTarget"));
            Assert.That(
                Rejected("{ 'difficulties': [ { 'id': 'x', 'unitMix': [ { 'unitId': 'worker', 'weight': 0 } ] } ] }").Item,
                Is.EqualTo("difficulties[0].unitMix[0].weight"));
            Assert.That(
                Rejected("{ 'difficulties': [ { 'id': 'x', 'unitMix': [ { 'unitId': 'worker' }, { 'unitId': 'worker' } ] } ] }").Item,
                Is.EqualTo("difficulties[0].unitMix[1].unitId"));
            Assert.That(Rejected("{ 'difficulties': [ { 'id': 'x' }, { 'id': 'x' } ] }").Item, Is.EqualTo("difficulties[1].id"));
            Assert.That(Rejected("{ 'difficulties': [] }").Item, Is.EqualTo("difficulties"));
            Assert.That(Rejected("{ 'aggression': 1 }").Item, Is.EqualTo("aggression"));
        }

        [Test]
        public void RefusalsKeepTheirWording()
        {
            Assert.That(
                Rejected("{ 'difficulties': [ { 'id': 'x', 'unitMix': [ { 'unitId': 'worker' }, { 'unitId': 'worker' } ] } ] }").Message,
                Does.Contain("is invalid: id 'worker' is used by more than one entry of unitMix"));
            Assert.That(
                Rejected("{ 'difficulties': [ { 'id': 'x' }, { 'id': 'x' } ] }").Message,
                Does.Contain("is invalid: id 'x' is used by more than one entry of difficulties"));
            Assert.That(Rejected("{ 'difficulties': [] }").Message, Does.Contain("difficulties must list at least one entry"));
            Assert.That(
                Rejected("{ 'defaultDifficultyId': 'x', 'difficulties': [ { 'id': 'x', 'buildOrder': [ 'tower' ] } ] }").Message,
                Does.Contain("'tower' is not in the buildings (known: headquarters, barracks)"));
        }

        [Test]
        public void AProblemInADifficultyNamesItsPlaceInTheAi()
        {
            var ai = new AiSpec("x", AiDifficultySpec.Create(new[] { new AiDifficultySpec("x", scoutUnitId: "ghost") }));

            var problem = AiCheck.Find(ai, UnitSpec.Defaults, BuildingSpec.Defaults);

            Assert.That(problem.File, Is.EqualTo(AiCheck.File));
            Assert.That(problem.Item, Is.EqualTo("difficulties[0].scoutUnitId"));
            Assert.That(problem.Problem, Does.StartWith("'ghost' is not in the units"));
        }

        [Test]
        public void ReadFallsBackToTheDefaultsAndSaysWhy()
        {
            var problems = new List<string>();

            Assert.That(AiJson.Read(new ContentSource(null, "Rts/ai"), Content.Default, problems), Is.SameAs(AiSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Rts] no 'Rts/ai' was found; using the built-in defaults"));

            problems.Clear();
            Assert.That(AiJson.Read(new ContentSource(Json.Of("{ 'difficulties': [ { 'id': 'x', 'attackArmySize': -1 } ] }"), "Rts/ai"), Content.Default, problems), Is.SameAs(AiSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("attackArmySize"));

            problems.Clear();
            Assert.That(AiJson.Read(new ContentSource(Shipped(), "Rts/ai"), Content.Default, problems), Is.Not.SameAs(AiSpec.Default));
            Assert.That(problems, Is.Empty);
        }

        private static AiSpec Parse(string json)
        {
            return AiJson.Parse(Json.Of(json), "ai.json", UnitSpec.Defaults, BuildingSpec.Defaults);
        }

        private static TuningJsonException Rejected(string json)
        {
            return Assert.Throws<TuningJsonException>(() => Parse(json));
        }

        private static string Describe(AiDifficultySpec difficulty)
        {
            return string.Join(
                " ",
                difficulty.Id,
                difficulty.NameKey,
                Text(difficulty.ReactionSeconds),
                string.Join(",", difficulty.BuildOrder),
                string.Join(",", difficulty.UnitMix.Select(mix => mix.UnitId + "=" + Text(mix.Weight))),
                difficulty.ScoutUnitId,
                Text(difficulty.ScoutSeconds),
                difficulty.AttackArmySize.ToString(CultureInfo.InvariantCulture),
                Text(difficulty.AttackIntervalSeconds),
                difficulty.AttackTarget.ToString(),
                Text(difficulty.RetreatHealth),
                Text(difficulty.DefendRadius),
                Text(difficulty.RallyDistance),
                Text(difficulty.SameSpotDistance));
        }

        private static string Text(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static string Shipped()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "Resources", "Rts", "ai.json");
                    if (File.Exists(path))
                    {
                        return File.ReadAllText(path);
                    }
                }
            }

            throw new FileNotFoundException("the shipped ai.json was not found above the test directory");
        }
    }
}
