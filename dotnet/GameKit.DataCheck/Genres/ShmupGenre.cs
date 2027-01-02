using System.Collections.Generic;
using ShmupKit = Shmup.Core;

namespace GameKit.DataCheck
{
    public sealed class ShmupGenre : Genre
    {
        private static readonly string[] _files =
        {
            "tuning", "patterns", "enemies", "stage", KitReaders.FeedbackFile, KitReaders.SoundsFile, KitReaders.TouchControlsFile,
        };

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public ShmupGenre()
            : base("shmup", "Shmup", ShmupKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = ShmupKit.ContentJson.Read(folder.Source("tuning"), folder.Source("patterns"), folder.Source("enemies"), folder.Source("stage"), problems);
            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            _ = KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
        }
    }
}
