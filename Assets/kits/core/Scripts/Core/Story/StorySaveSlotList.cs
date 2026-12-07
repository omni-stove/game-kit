using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // スロットの一覧の行。行を描き直すたびに置き場を読まないよう、一覧を開いたときの Read で 1 度だけ読んだ中身から文を作る。
    public sealed class StorySaveSlotList
    {
        private IReadOnlyList<StorySaveSlot> _slots = Array.Empty<StorySaveSlot>();

        // 最後の Read で読んだスロット。番号の順
        public IReadOnlyList<StorySaveSlot> Slots => _slots;

        // 行の Id (スロットの番号) を返す。saves が null なら行は無い。onlySaved なら保存のあるスロットだけにする。
        public IReadOnlyList<string> Read(StorySaveSlots saves, bool onlySaved)
        {
            _slots = saves != null ? saves.LoadAll() : Array.Empty<StorySaveSlot>();
            var ids = new List<string>(_slots.Count);
            foreach (var slot in _slots)
            {
                if (!onlySaved || slot.HasSave)
                {
                    ids.Add(IdOf(slot.Number));
                }
            }

            return ids.AsReadOnly();
        }

        // 読んでいない番号は null
        public StorySaveSlot Find(int number)
        {
            foreach (var slot in _slots)
            {
                if (slot.Number == number)
                {
                    return slot;
                }
            }

            return null;
        }

        // chapterName は保存の ChapterId から出す名前を返す。名前の引き方は内容の形でゲームごとに違うので、呼び手が渡す。null を返せば ChapterId をそのまま出す。
        public string Text(int number, TextLookup text, StorySaveKeySet keys, Func<string, string> chapterName)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            if (chapterName == null)
            {
                throw new ArgumentNullException(nameof(chapterName));
            }

            var slot = Find(number);
            if (slot == null || slot.Status == StorySaveSlotStatus.Empty)
            {
                return text.Format(keys.EmptySlot, number);
            }

            if (!slot.HasSave)
            {
                return text.Format(keys.BrokenSlot, number);
            }

            var chapterId = slot.Header.ChapterId;
            return text.Format(keys.Slot, number, chapterName(chapterId) ?? chapterId, slot.Header.SavedAtUtc.ToLocalTime());
        }

        public string Text(string id, TextLookup text, StorySaveKeySet keys, Func<string, string> chapterName)
        {
            return Text(NumberOf(id), text, keys, chapterName);
        }

        public static bool AnySaved(StorySaveSlots saves)
        {
            if (saves == null)
            {
                return false;
            }

            foreach (var slot in saves.LoadAll())
            {
                if (slot.HasSave)
                {
                    return true;
                }
            }

            return false;
        }

        public static string IdOf(int number)
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }

        public static int NumberOf(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            return int.Parse(id, NumberStyles.None, CultureInfo.InvariantCulture);
        }
    }
}
