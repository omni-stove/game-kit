using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheAction3DTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Action3D]"));
            Assert.That(
                ContentLog.SourceMissing(Log.Tag, "Action3D/rules"), Is.EqualTo("[Action3D] no 'Action3D/rules' was found; using the built-in defaults"));
            Assert.That(ContentLog.SourceRejected(Log.Tag, "rules: broken"), Is.EqualTo("[Action3D] rules: broken; using the built-in defaults"));
            Assert.That(
                ContentLog.ContentRejected(Log.Tag, "bad kind"),
                Is.EqualTo("[Action3D] the JSON files do not fit together (bad kind); using the built-in defaults for all of them"));
        }

        [Test]
        public void TheGameLinesNameWhatHappenedById()
        {
            Assert.That(Log.StageEntered("hub", null), Is.EqualTo("[Action3D] entered stage 'hub'"));
            Assert.That(Log.StageEntered("meadow", "door.meadow"), Is.EqualTo("[Action3D] entered stage 'meadow' through door 'door.meadow'"));
            Assert.That(Log.StarTaken("meadow", "meadow.star.box", true, 1, 5), Is.EqualTo("[Action3D] took star 'meadow.star.box' in stage 'meadow' (1 of 5)"));
            Assert.That(Log.StarTaken("meadow", "meadow.star.box", false, 1, 5), Is.EqualTo("[Action3D] took star 'meadow.star.box' again in stage 'meadow' (1 of 5)"));
            Assert.That(
                Log.DoorOpened("hub", "door.tower", "tower", 3),
                Is.EqualTo("[Action3D] door 'door.tower' in stage 'hub' to stage 'tower' opened at 3 stars"));
            Assert.That(Log.EnemyStomped("meadow", "meadow.walker", "walker"), Is.EqualTo("[Action3D] stomped 'meadow.walker' (walker) in stage 'meadow'"));
            Assert.That(Log.Fell("cavern", null), Is.EqualTo("[Action3D] fell in stage 'cavern'; back at the start"));
            Assert.That(Log.Fell("cavern", "cavern.ledge"), Is.EqualTo("[Action3D] fell in stage 'cavern'; back at checkpoint 'cavern.ledge'"));
            Assert.That(Log.Hurt("spiny", 1, 2), Is.EqualTo("[Action3D] hurt by 'spiny' for 1 (2 left)"));
            Assert.That(Log.LifeLost("cavern", 4, 2), Is.EqualTo("[Action3D] ran out of health in stage 'cavern'; dropped 4 coins, 2 lives left"));
            Assert.That(Log.Saved(3), Is.EqualTo("[Action3D] saved with 3 stars"));
            Assert.That(
                Log.SaveFailed("the disk is full"),
                Is.EqualTo("[Action3D] could not write the save (the disk is full); playing on, but the stars taken since the last save are not kept"));
            Assert.That(Log.SaveRejected("broken"), Is.EqualTo("[Action3D] broken; starting with no stars"));
            Assert.That(Log.SaveLeftOut("gone"), Is.EqualTo("[Action3D] gone; reading the rest of the save without it"));
            Assert.That(
                Log.SaveNotWritten("action3d", 2),
                Is.EqualTo("[Action3D] the save 'action3d' could not be read, so it is left as it is; playing on with 2 stars, but they are not kept"));
            Assert.That(Log.Ended(Outcome.Won, 12.5), Is.EqualTo("[Action3D] Won in 12.50s"));
            Assert.That(Log.Ended(Outcome.Lost, 3), Is.EqualTo("[Action3D] Lost in 3.00s"));
        }
    }
}
