using System;
using System.Collections.Generic;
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

        public static void Feedback(ContentSource source, string tag, ICollection<string> problems)
        {
            _ = ContentSourceReader.ReadOr(source, FeedbackJson.Parse, FeedbackSpec.Default, tag, problems);
        }

        public static void SaveSlots(ContentSource source, string tag, ICollection<string> problems)
        {
            _ = ContentSourceReader.ReadOr(source, StorySaveSlotJson.Parse, StorySaveSlotSpec.Default, tag, problems);
        }

        // 文の表が無ければ Play はキーをそのまま見せるだけなので、無いことは誤りにしない。
        public static void Strings(ContentSource source, string tag, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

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
            if (read == null)
            {
                throw new ArgumentNullException(nameof(read));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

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
