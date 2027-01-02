using System.Collections.Generic;
using RpgKit = Rpg.Core;

namespace GameKit.DataCheck
{
    public sealed class RpgGenre : Genre
    {
        // 一覧を選ぶ画面の入力。フィールドを歩く入力 (input) と同じく Unity の Input System で読む。
        public const string ScreenInputFile = "screen-input";

        private static readonly string[] _unchecked = { KitReaders.InputActionsFile, ScreenInputFile };

        public RpgGenre()
            : base("rpg", RpgKit.ContentFiles.Folder, RpgKit.Log.Tag, FileNames(), _unchecked)
        {
        }

        // 内容を読めなければフィールドとメニューは照らす相手が無いので読まない。Play もそこで止まる。
        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            var content = KitReaders.Refused(() => RpgKit.ContentJson.Read(file => folder.Source(RpgKit.ContentFiles.NameOf(file))), Tag, problems);
            KitReaders.Strings(folder.Source(KitReaders.StringsFile), Tag, problems);
            KitReaders.SaveSlots(folder.Source(KitReaders.SaveSlotsFile), Tag, problems);
            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            _ = KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
            if (content == null)
            {
                return;
            }

            var field = KitReaders.Refused(() => RpgKit.FieldContentJson.Read(content, file => folder.Source(RpgKit.FieldFiles.NameOf(file))), Tag, problems);
            var menu = KitReaders.Refused(() => RpgKit.MenuJson.Read(content, folder.Source(RpgKit.MenuJson.FileName)), Tag, problems);
            if (field == null || menu == null)
            {
                return;
            }

            var scripts = folder.Source(RpgKit.FieldFiles.NameOf(RpgKit.FieldFile.Scripts));
            _ = KitReaders.Refused(
                () =>
                {
                    RpgKit.FieldContentJson.CheckFacilities(field, menu, scripts.Name);
                    return field;
                },
                Tag,
                problems);
        }

        private static string[] FileNames()
        {
            var names = new List<string>();
            foreach (var file in RpgKit.ContentFiles.All)
            {
                names.Add(RpgKit.ContentFiles.NameOf(file));
            }

            foreach (var file in RpgKit.FieldFiles.All)
            {
                names.Add(RpgKit.FieldFiles.NameOf(file));
            }

            names.Add(RpgKit.MenuJson.FileName);
            names.Add(KitReaders.StringsFile);
            names.Add(KitReaders.SaveSlotsFile);
            names.Add(KitReaders.SoundsFile);
            names.Add(KitReaders.FeedbackFile);
            names.Add(KitReaders.TouchControlsFile);
            return names.ToArray();
        }
    }
}
