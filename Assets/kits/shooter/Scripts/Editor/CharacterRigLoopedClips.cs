using System.Collections.Generic;
using System.Linq;
using GameKit.Editor;

namespace Shooter.Editor
{
    public sealed class CharacterRigLoopedClips : IHumanoidLoopedClips
    {
        public IEnumerable<string> LoopedClipNames => CharacterRigClips.All().Where(c => c.Loop).Select(c => c.Name);
    }
}
