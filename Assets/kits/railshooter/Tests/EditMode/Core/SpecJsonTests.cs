using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class SpecJsonTests
    {
        [Test]
        public void AnEmptyFileTakesTheDefaults()
        {
            var spec = Parse("{}");

            Assert.That(spec.AreaHalfWidth, Is.EqualTo(Spec.DefaultAreaHalfWidth));
            Assert.That(spec.AreaHalfHeight, Is.EqualTo(Spec.DefaultAreaHalfHeight));
            Assert.That(spec.LockOnLimit, Is.EqualTo(Spec.DefaultLockOnLimit));
            Assert.That(spec.RollSeconds, Is.EqualTo(Spec.DefaultRollSeconds));
            Assert.That(spec.GaugeMax, Is.EqualTo(Spec.DefaultGaugeMax));
            Assert.That(spec.BoostScale, Is.EqualTo(Spec.DefaultBoostScale));
            Assert.That(spec.BrakeScale, Is.EqualTo(Spec.DefaultBrakeScale));
        }

        [Test]
        public void TheWrittenValuesAreRead()
        {
            var spec = Parse(
                "{'areaHalfWidth':7,'areaHalfHeight':3,'moveSpeed':12,'aimDistance':40,'aimHalfWidth':9,'aimHalfHeight':6,'aimSpeed':20," +
                "'health':5,'hitRadius':1,'shotSpeed':150,'shotInterval':0.2,'shotDamage':3,'shotRadius':0.5,'shotRange':200," +
                "'lockOnLimit':8,'lockOnDelay':0.3,'lockOnRadius':3,'lockOnRange':90,'homingSpeed':70,'homingDamage':4,'homingRadius':0.7,'homingSeconds':5," +
                "'rollSeconds':0.8,'rollCooldownSeconds':1,'gaugeMax':2,'gaugeDrainPerSecond':0.4,'gaugeRefillPerSecond':0.3,'gaugeRecover':0.5," +
                "'boostScale':1.5,'brakeScale':0.6,'ringRadius':4,'ringHeal':2,'chainBonus':50,'accuracyBonus':500}");

            Assert.That(spec.AreaHalfWidth, Is.EqualTo(7f));
            Assert.That(spec.AreaHalfHeight, Is.EqualTo(3f));
            Assert.That(spec.MoveSpeed, Is.EqualTo(12f));
            Assert.That(spec.AimDistance, Is.EqualTo(40f));
            Assert.That(spec.AimHalfWidth, Is.EqualTo(9f));
            Assert.That(spec.AimHalfHeight, Is.EqualTo(6f));
            Assert.That(spec.AimSpeed, Is.EqualTo(20f));
            Assert.That(spec.Health, Is.EqualTo(5));
            Assert.That(spec.HitRadius, Is.EqualTo(1f));
            Assert.That(spec.ShotSpeed, Is.EqualTo(150f));
            Assert.That(spec.ShotInterval, Is.EqualTo(0.2f));
            Assert.That(spec.ShotDamage, Is.EqualTo(3));
            Assert.That(spec.ShotRadius, Is.EqualTo(0.5f));
            Assert.That(spec.ShotRange, Is.EqualTo(200f));
            Assert.That(spec.LockOnLimit, Is.EqualTo(8));
            Assert.That(spec.LockOnDelay, Is.EqualTo(0.3f));
            Assert.That(spec.LockOnRadius, Is.EqualTo(3f));
            Assert.That(spec.LockOnRange, Is.EqualTo(90f));
            Assert.That(spec.HomingSpeed, Is.EqualTo(70f));
            Assert.That(spec.HomingDamage, Is.EqualTo(4));
            Assert.That(spec.HomingRadius, Is.EqualTo(0.7f));
            Assert.That(spec.HomingSeconds, Is.EqualTo(5f));
            Assert.That(spec.RollSeconds, Is.EqualTo(0.8f));
            Assert.That(spec.RollCooldownSeconds, Is.EqualTo(1f));
            Assert.That(spec.GaugeMax, Is.EqualTo(2f));
            Assert.That(spec.GaugeDrainPerSecond, Is.EqualTo(0.4f));
            Assert.That(spec.GaugeRefillPerSecond, Is.EqualTo(0.3f));
            Assert.That(spec.GaugeRecover, Is.EqualTo(0.5f));
            Assert.That(spec.Gauge.Max, Is.EqualTo(2f));
            Assert.That(spec.Gauge.SprintCostPerSecond, Is.EqualTo(0.4f));
            Assert.That(spec.Gauge.RegenPerSecond, Is.EqualTo(0.3f));
            Assert.That(spec.Gauge.RegenDelaySeconds, Is.EqualTo(0f));
            Assert.That(spec.Gauge.RecoverAmount, Is.EqualTo(0.5f));
            Assert.That(spec.Roll.MaxCharges, Is.EqualTo(1));
            Assert.That(spec.Roll.RechargeSeconds, Is.EqualTo(1.8f).Within(1e-6f));
            Assert.That(spec.Roll.CooldownSeconds, Is.EqualTo(0f));
            Assert.That(spec.Roll.Id, Is.EqualTo(Spec.RollAbilityId));
            Assert.That(spec.NormalShot.Speed, Is.EqualTo(150f));
            Assert.That(spec.NormalShot.Lifetime, Is.EqualTo(200f / 150f).Within(1e-6f));
            Assert.That(spec.BoostScale, Is.EqualTo(1.5f));
            Assert.That(spec.BrakeScale, Is.EqualTo(0.6f));
            Assert.That(spec.RingRadius, Is.EqualTo(4f));
            Assert.That(spec.RingHeal, Is.EqualTo(2));
            Assert.That(spec.ChainBonus, Is.EqualTo(50));
            Assert.That(spec.AccuracyBonus, Is.EqualTo(500));
        }

        [TestCase("{'lockOnLimit':0}", "lockOnLimit")]
        [TestCase("{'lockOnLimit':2.5}", "lockOnLimit")]
        [TestCase("{'lockOnDelay':-0.1}", "lockOnDelay")]
        [TestCase("{'health':0}", "health")]
        [TestCase("{'areaHalfWidth':-1}", "areaHalfWidth")]
        [TestCase("{'aimDistance':0}", "aimDistance")]
        [TestCase("{'rollSeconds':0}", "rollSeconds")]
        [TestCase("{'gaugeMax':0}", "gaugeMax")]
        [TestCase("{'gaugeRefillPerSecond':0}", "gaugeRefillPerSecond")]
        [TestCase("{'gaugeRecover':0}", "gaugeRecover")]
        [TestCase("{'gaugeMax':1,'gaugeRecover':1.5}", "gaugeRecover")]
        [TestCase("{'boostScale':0.5}", "boostScale")]
        [TestCase("{'brakeScale':1.5}", "brakeScale")]
        [TestCase("{'shotSpeed':'fast'}", "shotSpeed")]
        [TestCase("{'ringHeal':0}", "ringHeal")]
        [TestCase("{'ringRadius':-1}", "ringRadius")]
        [TestCase("{'chainBonus':-1}", "chainBonus")]
        [TestCase("{'accuracyBonus':-1}", "accuracyBonus")]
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
