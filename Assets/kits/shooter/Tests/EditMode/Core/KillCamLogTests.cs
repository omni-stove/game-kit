using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class KillCamLogTests
    {
        [Test]
        public void LogLinesCarryTheTag()
        {
            Assert.That(KillCamLog.Replaying("Player", "Enemy-1", 4f, 1f), Is.EqualTo("[KillCam] replaying Enemy-1 for 4.0s at 1.00x on Player"));
            Assert.That(KillCamLog.Finished("Player", "Enemy-1"), Is.EqualTo("[KillCam] finished replaying Enemy-1 on Player; switching to the killer view"));
            Assert.That(KillCamLog.NoRecord("Player", "Enemy-1"), Is.EqualTo("[KillCam] no record of Enemy-1 for Player; switching to the killer view"));
            Assert.That(KillCamLog.NoKiller("Player"), Is.EqualTo("[KillCam] no killer for Player; skipping the replay"));
            Assert.That(KillCamLog.Stopped("Player", "Enemy-1", "Respawned"), Is.EqualTo("[KillCam] stopped replaying Enemy-1 on Player (Respawned)"));
        }

        [Test]
        public void RulesJsonReadsKillCam()
        {
            var rules = GameRulesJson.Parse("{\"deathCamera\": \"KillCam\"}", "Rules/Test.json");

            Assert.That(rules.DeathCamera, Is.EqualTo(DeathCamera.KillCam));
        }
    }
}
