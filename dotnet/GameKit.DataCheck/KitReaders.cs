using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace GameKit.DataCheck
{
    // 複数のキットが同じ core の読み手で読むファイルの読み方。
    public static class KitReaders
    {
        public const string FeedbackFile = "feedback";
        public const string StringsFile = "strings";
        public const string SaveSlotsFile = "save-slots";
        public const string InputActionsFile = "input";
        public const string SoundsFile = "sounds";
        public const string TouchControlsFile = "touch-controls";

        public static FeedbackSpec Feedback(ContentSource source, string tag, ICollection<string> problems)
        {
            return ContentSourceReader.ReadOr(source, FeedbackJson.Parse, FeedbackSpec.Default, tag, problems);
        }

        // sounds.json が無くても SoundPlayer はカタログのクリップを Id のとおりに鳴らすので、無いことは誤りにしない。
        // 無いときと読めなかったときは null を返し、FeedbackSounds にキーを調べさせない。
        public static SoundSpec Sounds(ContentSource source, string tag, ICollection<string> problems)
        {
            ArgumentNullException.ThrowIfNull(problems);

            if (!source.Found)
            {
                return null;
            }

            return ContentSourceReader.ReadOr(source, SoundJson.Parse, null, tag, problems);
        }

        // キットが自分のフォルダに置くタッチ操作の並べ方。無ければ KitHost は core の既定の並べ方で出すので、無いことは誤りにしない。
        // 無いときと読めなかったときは null を返す。
        public static TouchControlsSpec TouchControls(ContentSource source, string tag, ICollection<string> problems)
        {
            ArgumentNullException.ThrowIfNull(problems);

            if (!source.Found)
            {
                return null;
            }

            return ContentSourceReader.ReadOr(source, TouchControlsJson.Parse, null, tag, problems);
        }

        // Play では sounds.json に無いキーもカタログに同じ Id があれば鳴るが、カタログはアセットで JSON からは見えないので、
        // feedback から鳴らす音は sounds.json に行を書かせ、書き漏れを誤りに数える。
        public static void FeedbackSounds(FeedbackSpec feedback, ContentSource feedbackSource, SoundSpec sounds, ContentSource soundsSource, string tag, ICollection<string> problems)
        {
            ArgumentNullException.ThrowIfNull(feedback);
            ArgumentNullException.ThrowIfNull(tag);
            ArgumentNullException.ThrowIfNull(problems);

            if (sounds == null)
            {
                return;
            }

            for (var i = 0; i < feedback.Feedbacks.Count; i++)
            {
                var entry = feedback.Feedbacks[i];
                if (entry.HasSound && sounds.Find(entry.Sound) == null)
                {
                    problems.Add(UnknownSound(tag, feedbackSource.Name, i, entry.Sound, soundsSource.Name));
                }
            }
        }

        public static string UnknownSound(string tag, string feedbackName, int index, string sound, string soundsName)
        {
            var item = FeedbackJson.FeedbacksItem + "[" + index.ToString(CultureInfo.InvariantCulture) + "]." + FeedbackJson.SoundItem;
            return tag + " the feedback JSON '" + feedbackName + "' (" + item + ") plays the sound '" + sound + "', which is not in the "
                + SoundJson.SoundsItem + " of '" + soundsName + "'";
        }

        public static void SaveSlots(ContentSource source, string tag, ICollection<string> problems)
        {
            _ = ContentSourceReader.ReadOr(source, StorySaveSlotJson.Parse, StorySaveSlotSpec.Default, tag, problems);
        }

        // 文の表が無ければ Play はキーをそのまま見せるだけなので、無いことは誤りにしない。
        public static void Strings(ContentSource source, string tag, ICollection<string> problems)
        {
            ArgumentNullException.ThrowIfNull(problems);

            if (!source.Found)
            {
                return;
            }

            if (!StringTable.TryParse(source.Text, null, out _, out var error))
            {
                problems.Add(tag + " the strings JSON '" + source.Name + "' is invalid: " + error);
            }
        }

        // 既定値に戻さず例外で断る読み手 (adv・rpg) を呼び、断られたら null を返してその文を problems に残す。
        public static T Refused<T>(Func<T> read, string tag, ICollection<string> problems)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(read);
            ArgumentNullException.ThrowIfNull(problems);

            try
            {
                return read();
            }
            catch (TuningJsonException e)
            {
                problems.Add(tag + " " + e.Message);
            }
            catch (ArgumentException e)
            {
                problems.Add(tag + " " + e.Message);
            }

            return null;
        }
    }
}
