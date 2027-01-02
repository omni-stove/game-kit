using GameKit.Core;
using NUnit.Framework;

namespace Rhythm.Core.Tests
{
    public sealed class SpecJsonTests
    {
        [Test]
        public void AnEmptyFileTakesTheDefaults()
        {
            var spec = Parse("{}");

            Assert.That(spec.LaneCount, Is.EqualTo(Spec.DefaultLaneCount));
            Assert.That(spec.ScrollSpeed, Is.EqualTo(Spec.DefaultScrollSpeed));
            Assert.That(spec.Judges, Is.EqualTo(Spec.DefaultJudges));
            Assert.That(spec.MissGauge, Is.EqualTo(Spec.DefaultMissGauge));
            Assert.That(spec.GaugeMax, Is.EqualTo(Spec.DefaultGaugeMax));
            Assert.That(spec.StartGauge, Is.EqualTo(Spec.DefaultStartGauge));
            Assert.That(spec.ClearGauge, Is.EqualTo(Spec.DefaultClearGauge));
            Assert.That(spec.ReleaseWindowMs, Is.EqualTo(Spec.DefaultReleaseWindowMs));
            Assert.That(spec.TopScore, Is.EqualTo(Spec.DefaultPerfectScore));
            Assert.That(spec.CalibrationBpm, Is.EqualTo(Spec.DefaultCalibrationBpm));
            Assert.That(spec.CalibrationBeats, Is.EqualTo(Spec.DefaultCalibrationBeats));
            Assert.That(spec.ResumeRewindSeconds, Is.EqualTo(Spec.DefaultResumeRewindSeconds));
        }

        [Test]
        public void TheCalibrationClicksAreRead()
        {
            var spec = Parse("{'calibrationBpm':96.5,'calibrationBeats':24}");

            Assert.That(spec.CalibrationBpm, Is.EqualTo(96.5));
            Assert.That(spec.CalibrationBeats, Is.EqualTo(24));
        }

        [TestCase(0.0)]
        [TestCase(3.5)]
        [TestCase(Spec.MaxResumeRewindSeconds)]
        public void TheResumeRewindIsRead(double seconds)
        {
            var spec = Parse("{'resumeRewindSeconds':" + seconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}");

            Assert.That(spec.ResumeRewindSeconds, Is.EqualTo(seconds));
        }

        [Test]
        public void TheDefaultJudgesUseTheCoreJudgeWindows()
        {
            var windows = Spec.Default.Windows;

            Assert.That(windows.Tiers, Has.Count.EqualTo(3));
            Assert.That(windows.Tiers[0].Id, Is.EqualTo(JudgeWindows.DefaultPerfectId));
            Assert.That(windows.Tiers[0].WindowMs, Is.EqualTo(JudgeWindows.DefaultPerfectMs));
            Assert.That(windows.Tiers[1].Id, Is.EqualTo(JudgeWindows.DefaultGreatId));
            Assert.That(windows.Tiers[1].WindowMs, Is.EqualTo(JudgeWindows.DefaultGreatMs));
            Assert.That(windows.Tiers[2].Id, Is.EqualTo(JudgeWindows.DefaultGoodId));
            Assert.That(windows.Tiers[2].WindowMs, Is.EqualTo(JudgeWindows.DefaultGoodMs));
        }

        [Test]
        public void TheWrittenValuesAreRead()
        {
            var spec = Parse(
                "{'laneCount':7,'scrollSpeed':1.5,'judges':[{'id':'just','windowMs':30,'score':300,'gauge':1.5},{'id':'near','windowMs':90,'score':800,'gauge':-0.5}]," +
                "'missGauge':-10,'gaugeMax':50,'startGauge':10,'clearGauge':40,'releaseWindowMs':80}");

            Assert.That(spec.LaneCount, Is.EqualTo(7));
            Assert.That(spec.ScrollSpeed, Is.EqualTo(1.5f));
            Assert.That(spec.Judges, Has.Count.EqualTo(2));
            Assert.That(spec.Judges[0].Id, Is.EqualTo("just"));
            Assert.That(spec.Judges[0].WindowMs, Is.EqualTo(30.0));
            Assert.That(spec.Judges[0].Score, Is.EqualTo(300));
            Assert.That(spec.Judges[0].Gauge, Is.EqualTo(1.5f));
            Assert.That(spec.Judges[1].Id, Is.EqualTo("near"));
            Assert.That(spec.Judges[1].Gauge, Is.EqualTo(-0.5f));
            Assert.That(spec.Windows.Judge(0.06).TierId, Is.EqualTo("near"));
            Assert.That(spec.TopScore, Is.EqualTo(800), "the top score is the highest one, not the narrowest tier's");
            Assert.That(spec.MissGauge, Is.EqualTo(-10f));
            Assert.That(spec.GaugeMax, Is.EqualTo(50f));
            Assert.That(spec.StartGauge, Is.EqualTo(10f));
            Assert.That(spec.ClearGauge, Is.EqualTo(40f));
            Assert.That(spec.ReleaseWindowMs, Is.EqualTo(80.0));
            Assert.That(spec.ReleaseWindowSeconds, Is.EqualTo(0.08).Within(1e-12));
        }

        [Test]
        public void AJudgeWithoutAGaugeLeavesTheGaugeAlone()
        {
            var spec = Parse("{'judges':[{'id':'hit','windowMs':100,'score':1}]}");

            Assert.That(spec.Judges[0].Gauge, Is.Zero);
        }

        [TestCase("{'laneCount':0}", "laneCount")]
        [TestCase("{'laneCount':65}", "laneCount")]
        [TestCase("{'scrollSpeed':0}", "scrollSpeed")]
        [TestCase("{'judges':[]}", "judges")]
        [TestCase("{'judges':[{'id':'wide','windowMs':80,'score':1},{'id':'narrow','windowMs':40,'score':1}]}", "judges")]
        [TestCase("{'judges':[{'id':'a','windowMs':40,'score':1},{'id':'a','windowMs':80,'score':1}]}", "judges[1].id")]
        [TestCase("{'judges':[{'windowMs':40,'score':1}]}", "judges[0].id")]
        [TestCase("{'judges':[{'id':'a','score':1}]}", "judges[0].windowMs")]
        [TestCase("{'judges':[{'id':'a','windowMs':0,'score':1}]}", "judges[0].windowMs")]
        [TestCase("{'judges':[{'id':'a','windowMs':40}]}", "judges[0].score")]
        [TestCase("{'judges':[{'id':'a','windowMs':40,'score':-1}]}", "judges[0].score")]
        [TestCase("{'judges':[{'id':'a','windowMs':40,'score':1,'combo':1}]}", "judges[0].combo")]
        [TestCase("{'gaugeMax':0}", "gaugeMax")]
        [TestCase("{'startGauge':101}", "startGauge")]
        [TestCase("{'startGauge':-1}", "startGauge")]
        [TestCase("{'gaugeMax':50,'clearGauge':70}", "clearGauge")]
        [TestCase("{'releaseWindowMs':-1}", "releaseWindowMs")]
        [TestCase("{'releaseWindowMs':1001}", "releaseWindowMs")]
        [TestCase("{'calibrationBpm':0}", "calibrationBpm")]
        [TestCase("{'calibrationBpm':100001}", "calibrationBpm")]
        [TestCase("{'calibrationBeats':7}", "calibrationBeats")]
        [TestCase("{'calibrationBeats':1001}", "calibrationBeats")]
        [TestCase("{'resumeRewindSeconds':-0.5}", "resumeRewindSeconds")]
        [TestCase("{'resumeRewindSeconds':10.5}", "resumeRewindSeconds")]
        [TestCase("{'speed':1}", "speed")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("tuning.json"));
        }

        private static Spec Parse(string json)
        {
            return SpecJson.Parse(json.Replace('\'', '"'), "tuning.json");
        }
    }
}
