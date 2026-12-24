using System.Collections.Generic;
using TopDownKit = TopDown.Core;

namespace GameKit.DataCheck
{
    public sealed class TopDownGenre : Genre
    {
        private static readonly string[] _files = { "tuning", "stamina", "enemies", "behaviors", "rooms", KitReaders.FeedbackFile };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public TopDownGenre()
            : base("topdown", "TopDown", TopDownKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = TopDownKit.ContentJson.Read(
                folder.Source("tuning"), folder.Source("stamina"), folder.Source("enemies"), folder.Source("behaviors"), folder.Source("rooms"), problems);
            KitReaders.Feedback(folder.Source(KitReaders.FeedbackFile), Tag, problems);
        }
    }
}
