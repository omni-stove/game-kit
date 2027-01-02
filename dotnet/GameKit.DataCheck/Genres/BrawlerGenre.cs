using System.Collections.Generic;
using BrawlerKit = Brawler.Core;

namespace GameKit.DataCheck
{
    public sealed class BrawlerGenre : Genre
    {
        private static readonly string[] _files =
        {
            "tuning", "moves", "enemies", "stages", "view", KitReaders.SoundsFile, KitReaders.FeedbackFile, KitReaders.TouchControlsFile,
        };

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public BrawlerGenre()
            : base("brawler", "Brawler", BrawlerKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = BrawlerKit.ContentJson.Read(folder.Source("tuning"), folder.Source("moves"), folder.Source("enemies"), folder.Source("stages"), problems);
            var view = folder.Source("view");
            _ = BrawlerKit.ViewJson.Read(view.Text, view.Name, problems);

            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
        }
    }
}
