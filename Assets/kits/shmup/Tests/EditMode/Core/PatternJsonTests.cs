using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class PatternJsonTests
    {
        [Test]
        public void APatternIsReadAndFoundById()
        {
            var catalog = Parse("{'patterns':[{'id':'burst','kind':'Ring','count':12,'angle':15,'speed':90,'acceleration':-5,'angularVelocity':30,'radius':2.5,'interval':0.1,'repeat':4,'visualId':'bullet.big'}]}");

            var pattern = catalog.Find("burst");

            Assert.That(pattern.Kind, Is.EqualTo(PatternKind.Ring));
            Assert.That(pattern.Count, Is.EqualTo(12));
            Assert.That(pattern.Angle, Is.EqualTo(15f));
            Assert.That(pattern.Speed, Is.EqualTo(90f));
            Assert.That(pattern.Acceleration, Is.EqualTo(-5f));
            Assert.That(pattern.AngularVelocity, Is.EqualTo(30f));
            Assert.That(pattern.Radius, Is.EqualTo(2.5f));
            Assert.That(pattern.Interval, Is.EqualTo(0.1f));
            Assert.That(pattern.Repeat, Is.EqualTo(4));
            Assert.That(pattern.VisualId, Is.EqualTo("bullet.big"));
        }

        [Test]
        public void LeftOutItemsTakeTheDefaults()
        {
            var pattern = Parse("{'patterns':[{'id':'one','kind':'Fan'}]}").Find("one");

            Assert.That(pattern.Count, Is.EqualTo(Pattern.DefaultCount));
            Assert.That(pattern.Angle, Is.EqualTo(Pattern.DefaultAngle));
            Assert.That(pattern.Spread, Is.EqualTo(Pattern.DefaultSpread));
            Assert.That(pattern.Speed, Is.EqualTo(Pattern.DefaultSpeed));
            Assert.That(pattern.Radius, Is.EqualTo(Pattern.DefaultRadius));
            Assert.That(pattern.Repeat, Is.EqualTo(Pattern.DefaultRepeat));
            Assert.That(pattern.VisualId, Is.Empty);
        }

        [Test]
        public void SequenceStepsAreOrderedByDelay()
        {
            var pattern = Parse(
                "{'patterns':[{'id':'a','kind':'Ring'},{'id':'b','kind':'Fan'}," +
                "{'id':'s','kind':'Sequence','steps':[{'patternId':'b','delay':2},{'patternId':'a'},{'patternId':'b','delay':1}]}]}").Find("s");

            Assert.That(pattern.Steps, Has.Count.EqualTo(3));
            Assert.That(pattern.Steps[0].PatternId, Is.EqualTo("a"));
            Assert.That(pattern.Steps[0].Delay, Is.Zero);
            Assert.That(pattern.Steps[1].Delay, Is.EqualTo(1f));
            Assert.That(pattern.Steps[2].Delay, Is.EqualTo(2f));
        }

        [Test]
        public void NoPatternsItemReadsAsAnEmptyCatalog()
        {
            Assert.That(Parse("{}").Patterns, Is.Empty);
        }

        [TestCase("{'patterns':[{'id':'x','kind':'Ring','count':0}]}", "patterns[0].count")]
        [TestCase("{'patterns':[{'id':'x','kind':'Wave'}]}", "patterns[0].kind")]
        [TestCase("{'patterns':[{'id':'x'}]}", "patterns[0].kind")]
        [TestCase("{'patterns':[{'kind':'Ring'}]}", "patterns[0].id")]
        [TestCase("{'patterns':[{'id':'x','kind':'Ring','color':'red'}]}", "patterns[0].color")]
        [TestCase("{'patterns':[{'id':'x','kind':'Ring','spread':30}]}", "patterns[0].spread")]
        [TestCase("{'patterns':[{'id':'x','kind':'Fan','spin':5}]}", "patterns[0].spin")]
        [TestCase("{'patterns':[{'id':'x','kind':'Fan','spread':400}]}", "patterns[0].spread")]
        [TestCase("{'patterns':[{'id':'x','kind':'Ring','speed':-1}]}", "patterns[0].speed")]
        [TestCase("{'patterns':[{'id':'x','kind':'Ring','repeat':0}]}", "patterns[0].repeat")]
        [TestCase("{'patterns':[{'id':'x','kind':'Sequence'}]}", "patterns[0].steps")]
        [TestCase("{'patterns':[{'id':'x','kind':'Ring','steps':[{'patternId':'x'}]}]}", "patterns[0].steps")]
        [TestCase("{'patterns':[{'id':'x','kind':'Sequence','steps':[{'patternId':'x','delay':-1}]}]}", "patterns[0].steps[0].delay")]
        [TestCase("{'patterns':[{'id':'x','kind':'Ring'},{'id':'x','kind':'Fan'}]}", "patterns[1].id")]
        [TestCase("{'patterns':[{'id':'s','kind':'Sequence','steps':[{'patternId':'missing'}]}]}", "patterns")]
        [TestCase("{'patterns':[{'id':'s','kind':'Sequence','steps':[{'patternId':'s'}]}]}", "patterns")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("patterns.json"));
        }

        private static PatternCatalog Parse(string json)
        {
            return PatternJson.Parse(json.Replace('\'', '"'), "patterns.json");
        }
    }
}
