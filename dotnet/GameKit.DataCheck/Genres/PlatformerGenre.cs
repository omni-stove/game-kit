using System.Collections.Generic;
using PlatformerKit = Platformer.Core;

namespace GameKit.DataCheck
{
    public sealed class PlatformerGenre : Genre
    {
        private static readonly string[] _files =
        {
            "tuning", "abilities", "enemies", "behaviors", "rooms", KitReaders.FeedbackFile, KitReaders.SoundsFile, KitReaders.TouchControlsFile,
        };

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public PlatformerGenre()
            : base("platformer", "Platformer", PlatformerKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = PlatformerKit.ContentJson.Read(
                folder.Source("tuning"), folder.Source("abilities"), folder.Source("enemies"), folder.Source("behaviors"), folder.Source("rooms"), problems);
            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            _ = KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
        }
    }
}
