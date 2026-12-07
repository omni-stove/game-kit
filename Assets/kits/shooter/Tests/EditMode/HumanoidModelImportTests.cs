using GameKit.Editor;
using NUnit.Framework;
using Shooter.Editor;

namespace Shooter.Tests.EditMode
{
    public sealed class HumanoidModelImportTests
    {
        private static readonly string[] _rigLoops =
        {
            CharacterRigClips.Idle, CharacterRigClips.Walk, CharacterRigClips.Run, CharacterRigClips.FastRun, CharacterRigClips.Crouch,
            CharacterRigClips.CrouchWalk, CharacterRigClips.Aim, CharacterRigClips.CrouchAim, CharacterRigClips.CoverLow,
            CharacterRigClips.CoverHigh, CharacterRigClips.CoverMid, CharacterRigClips.Downed,
            CharacterRigClips.Flinch, CharacterRigClips.Kneel, CharacterRigClips.Stumble, CharacterRigClips.Blast,
        };

        [Test]
        public void TheKitPassesTheLoopedClipsOfItsRig()
        {
            Assert.That(new CharacterRigLoopedClips().LoopedClipNames, Is.EquivalentTo(_rigLoops));
        }

        [Test]
        public void TheImporterLoopsTheKitsRigClips()
        {
            Assert.That(HumanoidModelImport.LoopedClips, Is.SupersetOf(_rigLoops));
            Assert.That(HumanoidModelImport.LoopedClips, Does.Not.Contain(CharacterRigClips.Dead), "the dead pose stops at its last frame");

            var folder = new HumanoidModelFolder { Folder = "Assets/M/" };
            Assert.That(HumanoidModelImport.Loops(folder, "Assets/M/walk.fbx"), Is.True, "names are matched without case");
            Assert.That(HumanoidModelImport.Loops(folder, "Assets/M/Dead.fbx"), Is.False);
        }
    }
}
