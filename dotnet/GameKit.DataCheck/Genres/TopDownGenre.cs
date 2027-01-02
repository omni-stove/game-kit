using System.Collections.Generic;
using TopDownKit = TopDown.Core;

namespace GameKit.DataCheck
{
    public sealed class TopDownGenre : Genre
    {
        private static readonly string[] _files =
        {
            "tuning", "stamina", "enemies", "behaviors", "rooms", KitReaders.FeedbackFile, KitReaders.SoundsFile, KitReaders.TouchControlsFile,
        };

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public TopDownGenre()
            : base("topdown", "TopDown", TopDownKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = TopDownKit.ContentJson.Read(
                folder.Source("tuning"), folder.Source("stamina"), folder.Source("enemies"), folder.Source("behaviors"), folder.Source("rooms"), problems);
            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            _ = KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
        }
    }
}
