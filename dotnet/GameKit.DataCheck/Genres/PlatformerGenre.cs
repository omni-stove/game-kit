using System.Collections.Generic;
using PlatformerKit = Platformer.Core;

namespace GameKit.DataCheck
{
    public sealed class PlatformerGenre : Genre
    {
        private static readonly string[] _files = { "tuning", "abilities", "enemies", "behaviors", "rooms", KitReaders.FeedbackFile };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public PlatformerGenre()
            : base("platformer", "Platformer", PlatformerKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = PlatformerKit.ContentJson.Read(
                folder.Source("tuning"), folder.Source("abilities"), folder.Source("enemies"), folder.Source("behaviors"), folder.Source("rooms"), problems);
            KitReaders.Feedback(folder.Source(KitReaders.FeedbackFile), Tag, problems);
        }
    }
}
