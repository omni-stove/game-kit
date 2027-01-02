using System.Collections.Generic;
using GameKit.Core;
using AdvKit = Adv.Core;

namespace GameKit.DataCheck
{
    public sealed class AdvGenre : Genre
    {
        private static readonly string[] _files =
        {
            AdvKit.CaseFiles.CharactersFile, AdvKit.CaseFiles.PlacesFile, AdvKit.CaseFiles.EvidenceFile, AdvKit.CaseFiles.ScriptsFile,
            AdvKit.CaseFiles.ChaptersFile, KitReaders.StringsFile, KitReaders.SaveSlotsFile, KitReaders.SoundsFile, KitReaders.FeedbackFile,
            KitReaders.TouchControlsFile,
        };

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public AdvGenre()
            : base("adv", AdvKit.CaseFiles.Folder, AdvKit.Log.Tag, _files, _unchecked)
        {
        }

        // 段階の種類は Play のブートストラップ (Adv.Runtime.Bootstrap.StageTypes) が Core の型から組む組と同じにする。Runtime は Unity 抜きでビルドできないため。
        public static StoryTypeSet<AdvKit.IStageType> StageTypes { get; } =
            AdvKit.ConfrontationStageTypes.AddTo(AdvKit.StageTypeSets.Default.With(new AdvKit.InvestigationStageType()));

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = KitReaders.Refused(() => AdvKit.CaseContentJson.Read(file => folder.Source(file), stageTypes: StageTypes), Tag, problems);
            KitReaders.Strings(folder.Source(KitReaders.StringsFile), Tag, problems);
            KitReaders.SaveSlots(folder.Source(KitReaders.SaveSlotsFile), Tag, problems);

            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            _ = KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
        }
    }
}
