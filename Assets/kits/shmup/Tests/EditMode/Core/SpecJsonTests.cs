using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class SpecJsonTests
    {
        [Test]
        public void AnEmptyFileTakesTheDefaults()
        {
            var spec = Parse("{}");

            Assert.That(spec.StepsPerSecond, Is.EqualTo(Spec.DefaultStepsPerSecond));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(Spec.DefaultMaxStepsPerFrame));
            Assert.That(spec.FieldWidth, Is.EqualTo(Spec.DefaultFieldWidth));
            Assert.That(spec.FieldHeight, Is.EqualTo(Spec.DefaultFieldHeight));
            Assert.That(spec.PlayerStart, Is.EqualTo(Spec.DefaultPlayerStart));
            Assert.That(spec.Lives, Is.EqualTo(Spec.DefaultLives));
            Assert.That(spec.Bombs, Is.EqualTo(Spec.DefaultBombs));
            Assert.That(spec.PhaseClearsBullets, Is.EqualTo(Spec.DefaultPhaseClearsBullets));
            Assert.That(spec.Shot, Is.SameAs(ShotSpec.DefaultWide));
            Assert.That(spec.FocusShot, Is.SameAs(ShotSpec.DefaultFocused));
            Assert.That(spec.PlayerVisualId, Is.EqualTo(Spec.DefaultPlayerVisualId));
            Assert.That(spec.BlinkSeconds, Is.EqualTo(Spec.DefaultBlinkSeconds));
            Assert.That(spec.PlayerFlipbook, Is.SameAs(FlipbookStates.DefaultMap));
            Assert.That(spec.EnemyFlipbook, Is.SameAs(FlipbookStates.DefaultMap));
            Assert.That(spec.EnemyHitSeconds, Is.EqualTo(Spec.DefaultEnemyHitSeconds));
            Assert.That(spec.EnemyDownSeconds, Is.EqualTo(Spec.DefaultEnemyDownSeconds));
            Assert.That(spec.MaxReplays, Is.EqualTo(Spec.DefaultMaxReplays));
        }

        [Test]
        public void TheReplaysToKeepAreRead()
        {
            Assert.That(Parse("{'maxReplays':3}").MaxReplays, Is.EqualTo(3));
        }

        [Test]
        public void AWrittenFlipbookMapReplacesTheWholeDefault()
        {
            var spec = Parse(
                "{'playerFlipbook':{'states':[{'stateKey':'bankLeft','clipId':'lean'},{'stateKey':'bankRight','clipId':'lean'}],'fallbackClipId':'cruise'}," +
                "'enemyFlipbook':{'states':[]},'enemyHitSeconds':0.25,'enemyDownSeconds':0}");

            Assert.That(spec.PlayerFlipbook.States, Has.Count.EqualTo(2));
            Assert.That(spec.PlayerFlipbook.ClipFor(FlipbookStates.BankLeft), Is.EqualTo("lean"));
            Assert.That(spec.PlayerFlipbook.ClipFor(FlipbookStates.BankRight), Is.EqualTo("lean"));
            Assert.That(spec.PlayerFlipbook.ClipFor(FlipbookStates.Hit), Is.EqualTo("cruise"), "a state left out falls back");
            Assert.That(spec.EnemyFlipbook.States, Is.Empty);
            Assert.That(spec.EnemyFlipbook.HasFallback, Is.False, "fallbackClipId left out is empty, not the default's");
            Assert.That(spec.EnemyFlipbook.ClipFor(FlipbookStates.Idle), Is.Empty);
            Assert.That(spec.EnemyHitSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.EnemyDownSeconds, Is.Zero);
        }

        [Test]
        public void TheWrittenValuesAreRead()
        {
            var spec = Parse(
                "{'stepsPerSecond':50,'maxStepsPerFrame':3,'fieldWidth':200,'fieldHeight':300,'fieldMargin':4,'enemyBulletCapacity':64,'shotCapacity':32,'playerStart':[100,20],'playerEdge':5," +
                "'moveSpeed':200,'focusSpeed':50,'stickDeadZone':0.3,'hitRadius':2,'grazeRadius':12,'lives':5,'bombs':1,'bombSeconds':3," +
                "'hitInvincibleSeconds':1.5,'blinkSeconds':0.25,'grazeScore':7,'phaseClearsBullets':false,'playerVisualId':'ship.red','hitboxVisualId':'dot','bombVisualId':'flash'}");

            Assert.That(spec.StepsPerSecond, Is.EqualTo(50));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(3));
            Assert.That(spec.StepSeconds, Is.EqualTo(0.02f));
            Assert.That(spec.FieldWidth, Is.EqualTo(200f));
            Assert.That(spec.FieldHeight, Is.EqualTo(300f));
            Assert.That(spec.FieldMargin, Is.EqualTo(4f));
            Assert.That(spec.EnemyBulletCapacity, Is.EqualTo(64));
            Assert.That(spec.ShotCapacity, Is.EqualTo(32));
            Assert.That(spec.PlayerStart, Is.EqualTo(new Vector2(100f, 20f)));
            Assert.That(spec.PlayerEdge, Is.EqualTo(5f));
            Assert.That(spec.MoveSpeed, Is.EqualTo(200f));
            Assert.That(spec.FocusSpeed, Is.EqualTo(50f));
            Assert.That(spec.StickDeadZone, Is.EqualTo(0.3f));
            Assert.That(spec.HitRadius, Is.EqualTo(2f));
            Assert.That(spec.GrazeRadius, Is.EqualTo(12f));
            Assert.That(spec.Lives, Is.EqualTo(5));
            Assert.That(spec.Bombs, Is.EqualTo(1));
            Assert.That(spec.BombSeconds, Is.EqualTo(3f));
            Assert.That(spec.HitInvincibleSeconds, Is.EqualTo(1.5f));
            Assert.That(spec.BlinkSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.GrazeScore, Is.EqualTo(7));
            Assert.That(spec.PhaseClearsBullets, Is.False);
            Assert.That(spec.PlayerVisualId, Is.EqualTo("ship.red"));
            Assert.That(spec.HitboxVisualId, Is.EqualTo("dot"));
            Assert.That(spec.BombVisualId, Is.EqualTo("flash"));
            Assert.That(spec.Area.Max, Is.EqualTo(new Vector2(200f, 300f)));
        }

        [Test]
        public void APartOfAShotKeepsTheRestOfTheDefault()
        {
            var spec = Parse("{'shot':{'damage':3},'focusShot':{'count':4,'visualId':'laser'}}");

            Assert.That(spec.Shot.Damage, Is.EqualTo(3));
            Assert.That(spec.Shot.Count, Is.EqualTo(ShotSpec.DefaultWide.Count));
            Assert.That(spec.Shot.Spread, Is.EqualTo(ShotSpec.DefaultWide.Spread));
            Assert.That(spec.FocusShot.Count, Is.EqualTo(4));
            Assert.That(spec.FocusShot.Gap, Is.EqualTo(ShotSpec.DefaultFocused.Gap));
            Assert.That(spec.FocusShot.VisualId, Is.EqualTo("laser"));
        }

        [Test]
        public void WithoutAStartThePlayerStartsAtTheBottomMiddle()
        {
            Assert.That(Parse("{'fieldWidth':100,'fieldHeight':60}").PlayerStart, Is.EqualTo(new Vector2(50f, 30f)));
        }

        [Test]
        public void WithoutAStartAWidePlayerStartsItsEdgeAboveTheBottom()
        {
            var spec = Parse("{'playerEdge':60,'lives':5}");

            Assert.That(spec.PlayerStart, Is.EqualTo(new Vector2(Spec.DefaultFieldWidth / 2f, 60f)));
            Assert.That(spec.PlayerEdge, Is.EqualTo(60f));
            Assert.That(spec.Lives, Is.EqualTo(5), "the other items are still read");
        }

        [TestCase("{'stepsPerSecond':0}", "stepsPerSecond")]
        [TestCase("{'maxStepsPerFrame':0}", "maxStepsPerFrame")]
        [TestCase("{'fieldWidth':0}", "fieldWidth")]
        [TestCase("{'lives':0}", "lives")]
        [TestCase("{'bombs':-1}", "bombs")]
        [TestCase("{'hitRadius':5,'grazeRadius':4}", "grazeRadius")]
        [TestCase("{'stickDeadZone':1}", "stickDeadZone")]
        [TestCase("{'playerStart':[500,10]}", "playerStart")]
        [TestCase("{'playerStart':[1,2,3]}", "playerStart")]
        [TestCase("{'playerEdge':300}", "playerEdge")]
        [TestCase("{'blinkSeconds':0}", "blinkSeconds")]
        [TestCase("{'shot':{'speed':0}}", "shot.speed")]
        [TestCase("{'focusShot':{'size':2}}", "focusShot.size")]
        [TestCase("{'phaseClearsBullets':1}", "phaseClearsBullets")]
        [TestCase("{'speed':1}", "speed")]
        [TestCase("{'enemyHitSeconds':-1}", "enemyHitSeconds")]
        [TestCase("{'enemyDownSeconds':-0.5}", "enemyDownSeconds")]
        [TestCase("{'maxReplays':0}", "maxReplays")]
        [TestCase("{'playerFlipbook':{}}", "playerFlipbook.states")]
        [TestCase("{'playerFlipbook':{'states':[],'speed':1}}", "playerFlipbook.speed")]
        [TestCase("{'enemyFlipbook':{'states':[{'stateKey':'idle'}]}}", "enemyFlipbook.states[0].clipId")]
        [TestCase("{'enemyFlipbook':{'states':[{'stateKey':'idle','clipId':'a'},{'stateKey':'idle','clipId':'b'}]}}", "enemyFlipbook.states[1].stateKey")]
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
