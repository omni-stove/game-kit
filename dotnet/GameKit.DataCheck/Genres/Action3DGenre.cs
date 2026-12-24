using System.Collections.Generic;
using Action3DKit = Action3D.Core;

namespace GameKit.DataCheck
{
    public sealed class Action3DGenre : Genre
    {
        private static readonly string[] _files = { "tuning", "enemies", "stages", "camera", KitReaders.FeedbackFile };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public Action3DGenre()
            : base("action3d", "Action3D", Action3DKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = Action3DKit.ContentJson.Read(folder.Source("tuning"), folder.Source("enemies"), folder.Source("stages"), problems);
            _ = Action3DKit.OrbitJson.Read(folder.Source("camera"), problems);
            KitReaders.Feedback(folder.Source(KitReaders.FeedbackFile), Tag, problems);
        }
    }
}
