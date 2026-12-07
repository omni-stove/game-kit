using System;
using System.IO;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 番号のスロットへのセーブとロード。何を書き何を戻すかはゲームが渡し、ここは前提の確かめと、断った理由のログを受け持つ。
    public sealed class StorySaveSlotActions
    {
        private readonly UnityEngine.Object _context;

        public StorySaveSlotActions(string logTag, UnityEngine.Object context = null)
        {
            LogTag = logTag ?? throw new ArgumentNullException(nameof(logTag));
            _context = context;
        }

        public string LogTag { get; }

        // refusal は今は書けない理由で、書けるなら null か空。write は前提を満たしたときだけ呼ぶ。
        // 書けなければ理由をログに出して false を返す。number が saves のスロットに無ければ投げる。
        public bool Save(StorySaveSlots saves, int number, string refusal, Func<(string ChapterId, string Data)> write)
        {
            if (write == null)
            {
                throw new ArgumentNullException(nameof(write));
            }

            if (saves == null)
            {
                Debug.LogWarning(StorySaveLog.SaveRefused(LogTag, number, StorySaveLog.NoStorage), _context);
                return false;
            }

            CheckNumber(saves, number);
            if (!string.IsNullOrEmpty(refusal))
            {
                Debug.LogWarning(StorySaveLog.SaveRefused(LogTag, number, refusal), _context);
                return false;
            }

            var entry = write();
            try
            {
                saves.Save(number, entry.ChapterId, entry.Data, DateTime.UtcNow);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError(StorySaveLog.SaveRefused(LogTag, number, e.Message), _context);
                return false;
            }

            return true;
        }

        // apply は保存のあるスロットを今のゲームに戻す。FormatException か ArgumentException を投げれば今の内容に合わない保存として断る。
        // 戻せなければ理由をログに出して false を返す。number が saves のスロットに無ければ投げる。
        public bool Load(StorySaveSlots saves, int number, Action<StorySaveSlot> apply)
        {
            if (apply == null)
            {
                throw new ArgumentNullException(nameof(apply));
            }

            if (saves == null)
            {
                Debug.LogWarning(StorySaveLog.LoadRefused(LogTag, number, StorySaveLog.NoStorage), _context);
                return false;
            }

            CheckNumber(saves, number);
            var slot = saves.Load(number);
            if (!slot.HasSave)
            {
                Debug.LogWarning(StorySaveLog.LoadRefused(LogTag, number, StorySaveLog.WhyNotLoaded(slot)), _context);
                return false;
            }

            try
            {
                apply(slot);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(StorySaveLog.LoadRefused(LogTag, number, e.Message), _context);
                return false;
            }

            return true;
        }

        private static void CheckNumber(StorySaveSlots saves, int number)
        {
            if (!saves.IsValidNumber(number))
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "number must be one of the save slots");
            }
        }
    }
}
