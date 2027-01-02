using System.Collections.Generic;
using TacticsKit = Tactics.Core;

namespace GameKit.DataCheck
{
    public sealed class TacticsGenre : Genre
    {
        private static readonly string[] _files =
        {
            "rules", "terrain", "units", "ai", "map", KitReaders.SoundsFile, KitReaders.FeedbackFile, KitReaders.TouchControlsFile,
        };

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public TacticsGenre()
            : base("tactics", "Tactics", TacticsKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = TacticsKit.ContentJson.Read(
                folder.Source("rules"), folder.Source("terrain"), folder.Source("units"), folder.Source("ai"), folder.Source("map"), problems);

            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
        }
    }
}
