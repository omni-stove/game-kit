using System.Collections.Generic;
using RtsKit = Rts.Core;

namespace GameKit.DataCheck
{
    public sealed class RtsGenre : Genre
    {
        private static readonly string[] _files =
        {
            "rules", "factions", "terrain", "resources", "units", "buildings", "maps", "movement", "combat", "economy", "view", "ai",
            RtsKit.RtsVoiceJson.ResourceName, KitReaders.StringsFile,
            KitReaders.SoundsFile, KitReaders.FeedbackFile, KitReaders.TouchControlsFile,
        };

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public RtsGenre()
            : base("rts", "Rts", RtsKit.Log.Tag, _files, _unchecked)
        {
        }

        // 戦闘・経済・AI・声は内容の Id を引くので、内容を読めなかったときも Play と同じく既定の内容に照らして読む。
        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            var content = RtsKit.ContentJson.Read(
                folder.Source("rules"),
                folder.Source("factions"),
                folder.Source("terrain"),
                folder.Source("resources"),
                folder.Source("units"),
                folder.Source("buildings"),
                folder.Source("maps"),
                RtsKit.DefeatKinds.Standard(),
                problems);
            _ = RtsKit.StandardMatch.ReadMovement(folder.Source("movement"), problems);
            _ = RtsKit.StandardMatch.ReadCombat(folder.Source("combat"), content, problems);
            _ = RtsKit.EconomyJson.Read(folder.Source("economy"), content, problems);
            _ = RtsKit.ViewJson.Read(folder.Source("view"), problems);
            _ = RtsKit.AiJson.Read(folder.Source("ai"), content, problems);
            _ = RtsKit.RtsVoiceJson.Read(folder.Source(RtsKit.RtsVoiceJson.ResourceName), content, problems);
            KitReaders.Strings(folder.Source(KitReaders.StringsFile), Tag, problems);

            // 手触りから鳴らす音は、Play と同じく同じフォルダ (無ければキットのフォルダ) の sounds.json に照らす。
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            _ = KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
        }
    }
}
