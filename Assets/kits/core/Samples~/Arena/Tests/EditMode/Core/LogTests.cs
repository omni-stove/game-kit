using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheArenaTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Arena]"));
            Assert.That(ContentLog.SourceMissing(Log.Tag, "Arena/parts"), Is.EqualTo("[Arena] no 'Arena/parts' was found; using the built-in defaults"));
            Assert.That(ContentLog.SourceRejected(Log.Tag, "parts: broken"), Is.EqualTo("[Arena] parts: broken; using the built-in defaults"));
            Assert.That(
                ContentLog.ContentRejected(Log.Tag, "no robot"),
                Is.EqualTo("[Arena] the JSON files do not fit together (no robot); using the built-in defaults for all of them"));
        }

        [Test]
        public void AFailedSaveNamesTheSlotAndKeepsTheLoadout()
        {
            Assert.That(
                Log.SaveFailed("arena-parts", "disk full"),
                Is.EqualTo("[Arena] the owned parts could not be saved to 'arena-parts': disk full; the loadout is kept until the game ends"));
        }

        [Test]
        public void AMissingPickNamesTheIdAndWhatIsUsedInstead()
        {
            Assert.That(
                Log.PickMissing("robot", "robot.gone", "robot.bastion"),
                Is.EqualTo("[Arena] no robot 'robot.gone' in the JSON; using 'robot.bastion'"));
            Assert.That(Log.PickMissing("stage", null, "stage.open"), Is.EqualTo("[Arena] no stage '' in the JSON; using 'stage.open'"));
        }

        [Test]
        public void AKitHostThatCannotBePreparedIsReportedAndThePlayGoesOn()
        {
            Assert.That(
                Log.KitHostFailed("bad prefix"),
                Is.EqualTo("[Arena] the pause menu and the settings could not be prepared: bad prefix; playing without them"));
        }

        [Test]
        public void TheEndLineNamesTheWinnerOrADrawAndTheTime()
        {
            Assert.That(Log.Ended(Side.Alpha, 12.5), Is.EqualTo("[Arena] Side 0 won after 12.50s"));
            Assert.That(Log.Ended(null, 180), Is.EqualTo("[Arena] a draw after 180.00s"));
        }
    }
}
