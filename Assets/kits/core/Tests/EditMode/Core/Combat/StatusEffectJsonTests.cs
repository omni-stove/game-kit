using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StatusEffectJsonTests
    {
        private const string _effect = "effect";
        private static readonly string[] _topItems = { _effect };
        private static readonly StatusEffectJsonFormat _weaponLike = new StatusEffectJsonFormat("kind", "burn", true);
        private static readonly string[] _defaultItems = { "kindId", "durationSeconds", "tickSeconds", "damagePerTick", "visualId" };
        private static readonly string[] _weaponLikeItems = { "kind", "durationSeconds", "tickSeconds", "damagePerTick", "visualId" };

        [Test]
        public void ReadsEveryItem()
        {
            var effect = Read("{ \"effect\": { \"kindId\": \"poison\", \"durationSeconds\": 3, \"tickSeconds\": 0.5, \"damagePerTick\": 2, \"visualId\": \"fx.poison\" } }");

            Assert.That(effect.KindId, Is.EqualTo("poison"));
            Assert.That(effect.DurationSeconds, Is.EqualTo(3f));
            Assert.That(effect.TickSeconds, Is.EqualTo(0.5f));
            Assert.That(effect.DamagePerTick, Is.EqualTo(2));
            Assert.That(effect.VisualId, Is.EqualTo("fx.poison"));
        }

        [Test]
        public void AMissingObjectIsNoEffect()
        {
            Assert.That(Read("{}"), Is.Null);
            Assert.That(Read("{}", _weaponLike), Is.Null);
        }

        [Test]
        public void TheDefaultFormatLeavesOutTheDamageAsZeroButNeedsTheKind()
        {
            var effect = Read("{ \"effect\": { \"kindId\": \"slow\", \"durationSeconds\": 2, \"tickSeconds\": 1 } }");

            Assert.That(effect.DamagePerTick, Is.EqualTo(0));
            Assert.That(effect.VisualId, Is.Empty);
            Assert.That(ItemOf("{ \"effect\": { \"durationSeconds\": 2, \"tickSeconds\": 1 } }"), Is.EqualTo("effect.kindId"));
            Assert.That(ItemOf("{ \"effect\": { \"kindId\": \" \", \"durationSeconds\": 2, \"tickSeconds\": 1 } }"), Is.EqualTo("effect.kindId"));
        }

        [Test]
        public void AFormatWithADefaultKindReadsAMissingOrBlankKindAsIt()
        {
            Assert.That(Read("{ \"effect\": { \"durationSeconds\": 2, \"tickSeconds\": 1, \"damagePerTick\": 1 } }", _weaponLike).KindId, Is.EqualTo("burn"));
            Assert.That(Read("{ \"effect\": { \"kind\": \"  \", \"durationSeconds\": 2, \"tickSeconds\": 1, \"damagePerTick\": 1 } }", _weaponLike).KindId, Is.EqualTo("burn"));
            Assert.That(Read("{ \"effect\": { \"kind\": \" acid \", \"durationSeconds\": 2, \"tickSeconds\": 1, \"damagePerTick\": 1 } }", _weaponLike).KindId, Is.EqualTo("acid"));
        }

        [Test]
        public void AFormatCanRequireTheDamage()
        {
            Assert.That(ItemOf("{ \"effect\": { \"kind\": \"acid\", \"durationSeconds\": 2, \"tickSeconds\": 1 } }", _weaponLike), Is.EqualTo("effect.damagePerTick"));
        }

        [Test]
        public void OnlyTheFormatsKindItemIsKnown()
        {
            Assert.Throws<TuningJsonException>(() => Read("{ \"effect\": { \"kind\": \"acid\", \"kindId\": \"acid\", \"durationSeconds\": 2, \"tickSeconds\": 1 } }"));
            Assert.Throws<TuningJsonException>(() => Read("{ \"effect\": { \"kindId\": \"acid\", \"durationSeconds\": 2, \"tickSeconds\": 1, \"damagePerTick\": 1 } }", _weaponLike));
        }

        [TestCase("{ \"effect\": { \"kindId\": \"a\", \"tickSeconds\": 1 } }", "effect.durationSeconds")]
        [TestCase("{ \"effect\": { \"kindId\": \"a\", \"durationSeconds\": 2 } }", "effect.tickSeconds")]
        [TestCase("{ \"effect\": { \"kindId\": \"a\", \"durationSeconds\": 0, \"tickSeconds\": 1 } }", "effect.durationSeconds")]
        [TestCase("{ \"effect\": { \"kindId\": \"a\", \"durationSeconds\": 2, \"tickSeconds\": 0.001 } }", "effect.tickSeconds")]
        [TestCase("{ \"effect\": { \"kindId\": \"a\", \"durationSeconds\": 2, \"tickSeconds\": 1, \"damagePerTick\": -1 } }", "effect.damagePerTick")]
        [TestCase("{ \"effect\": { \"kindId\": \"a\", \"durationSeconds\": 2, \"tickSeconds\": 1, \"damagePerTick\": 1.5 } }", "effect.damagePerTick")]
        [TestCase("{ \"effect\": { \"kindId\": 3, \"durationSeconds\": 2, \"tickSeconds\": 1 } }", "effect.kindId")]
        [TestCase("{ \"effect\": { \"kindId\": \"a\", \"durationSeconds\": 2, \"tickSeconds\": 1, \"visualId\": 1 } }", "effect.visualId")]
        public void RefusesABadItemByItsPath(string json, string item)
        {
            Assert.That(ItemOf(json), Is.EqualTo(item));
        }

        [Test]
        public void TheKindIsRefusedByTheFormatsItemName()
        {
            var noDefault = new StatusEffectJsonFormat("kind", null, false);

            Assert.That(ItemOf("{ \"effect\": { \"kind\": \"\", \"durationSeconds\": 2, \"tickSeconds\": 1 } }", noDefault), Is.EqualTo("effect.kind"));
        }

        [Test]
        public void WritesWhatItReads()
        {
            var effect = new StatusEffectSpec("poison", 3f, 0.5f, 2, "fx.poison");

            var read = Read(Written(effect, StatusEffectJsonFormat.Default));

            Assert.That(read.KindId, Is.EqualTo("poison"));
            Assert.That(read.DurationSeconds, Is.EqualTo(3f));
            Assert.That(read.TickSeconds, Is.EqualTo(0.5f));
            Assert.That(read.DamagePerTick, Is.EqualTo(2));
            Assert.That(read.VisualId, Is.EqualTo("fx.poison"));
        }

        [Test]
        public void WritesTheFormatsKindItemAndLeavesOutAnEmptyVisual()
        {
            var json = Written(new StatusEffectSpec("acid", 2f, 1f, 1), _weaponLike);

            Assert.That(json, Does.Contain("\"kind\": \"acid\""));
            Assert.That(json, Does.Not.Contain("kindId"));
            Assert.That(json, Does.Not.Contain("visualId"));
            Assert.That(Read(json, _weaponLike).KindId, Is.EqualTo("acid"));
        }

        [Test]
        public void TheDefaultFormatUsesTheSharedItemNames()
        {
            Assert.That(StatusEffectJson.ItemNames, Is.EqualTo(_defaultItems));
            Assert.That(_weaponLike.ItemNames, Is.EqualTo(_weaponLikeItems));
            Assert.That(StatusEffectJsonFormat.Default.DefaultKindId, Is.Empty);
            Assert.That(StatusEffectJsonFormat.Default.RequiresDamagePerTick, Is.False);
        }

        [Test]
        public void RefusesBadArguments()
        {
            Assert.Throws<ArgumentException>(() => new StatusEffectJsonFormat(" ", null, false));
            Assert.Throws<ArgumentException>(() => new StatusEffectJsonFormat("tickSeconds", null, false));
            Assert.Throws<ArgumentNullException>(() => StatusEffectJson.Write(null, new StatusEffectSpec("a", 1f, 1f, 0)));
            Assert.Throws<ArgumentNullException>(() => StatusEffectJson.Write(new JsonWriter(), null));
            Assert.Throws<ArgumentNullException>(() => StatusEffectJson.Read(null, _effect));
            Assert.Throws<ArgumentNullException>(() => StatusEffectJson.ReadFields(null, StatusEffectJsonFormat.Default));
        }

        private static StatusEffectSpec Read(string json)
        {
            return Read(json, StatusEffectJsonFormat.Default);
        }

        private static StatusEffectSpec Read(string json, StatusEffectJsonFormat format)
        {
            return SpecJsonReader.Read(json, "effect.json", "status effect", _topItems, fields => StatusEffectJson.Read(fields, _effect, format));
        }

        private static string ItemOf(string json)
        {
            return ItemOf(json, StatusEffectJsonFormat.Default);
        }

        private static string ItemOf(string json, StatusEffectJsonFormat format)
        {
            return Assert.Throws<TuningJsonException>(() => Read(json, format)).Item;
        }

        private static string Written(StatusEffectSpec effect, StatusEffectJsonFormat format)
        {
            var writer = new JsonWriter();
            writer.BeginObject(_effect);
            StatusEffectJson.Write(writer, effect, format);
            writer.EndObject();
            return writer.Finish();
        }
    }
}
