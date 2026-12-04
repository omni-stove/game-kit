using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BackupSaveJsonTests
    {
        private const string _source = "save-backup.json";

        private static readonly string[] _expectedItemNames = { "generations" };

        [Test]
        public void TheDefaultKeepsThreeGenerations()
        {
            Assert.That(BackupSaveSpec.Default.Generations, Is.EqualTo(3));
            Assert.That(new BackupSaveSpec().Generations, Is.EqualTo(3));
        }

        [Test]
        public void TheSpecRefusesCountsOutOfRange()
        {
            Assert.That(new BackupSaveSpec(1).Generations, Is.EqualTo(1));
            Assert.That(new BackupSaveSpec(16).Generations, Is.EqualTo(16));

            var zero = Assert.Throws<ArgumentOutOfRangeException>(() => new BackupSaveSpec(0));
            var tooMany = Assert.Throws<ArgumentOutOfRangeException>(() => new BackupSaveSpec(17));

            Assert.That(zero.ParamName, Is.EqualTo("generations"));
            Assert.That(tooMany.ParamName, Is.EqualTo("generations"));
        }

        [Test]
        public void ReadsTheGenerations()
        {
            Assert.That(BackupSaveJson.Parse("{\"generations\": 5}", _source).Generations, Is.EqualTo(5));
        }

        [Test]
        public void ALeftOutItemUsesTheDefault()
        {
            Assert.That(BackupSaveJson.Parse("{}", _source).Generations, Is.EqualTo(3));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(BackupSaveJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(BackupSaveJson.ResourcePath, Is.EqualTo("Tuning/save-backup"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"generations\": 0}").Item, Is.EqualTo("generations"));
            Assert.That(Reject("{\"generations\": 17}").Item, Is.EqualTo("generations"));
            Assert.That(Reject("{\"generations\": 2.5}").Item, Is.EqualTo("generations"));
            Assert.That(Reject("{\"generations\": \"3\"}").Item, Is.EqualTo("generations"));
            Assert.That(Reject("{\"generation\": 3}").Item, Is.EqualTo("generation"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => BackupSaveJson.Parse("{\"generations\": ", _source));
            Assert.Throws<TuningJsonException>(() => BackupSaveJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => BackupSaveJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => BackupSaveJson.Parse(json, _source));
        }
    }
}
