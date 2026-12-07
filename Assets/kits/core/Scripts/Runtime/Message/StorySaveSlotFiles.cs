using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 番号付きのセーブスロットを、ほかのセーブと同じ FileSaveStorage の置き場に書く。
    public static class StorySaveSlotFiles
    {
        public const string LogTag = "[StorySave]";

        // tuning が null なら Resources/Tuning/story-save-slots から読み、それも無ければ既定のスロット数で作る。
        public static StorySaveSlots CreateDefault(TextAsset tuning = null)
        {
            return new StorySaveSlots(FileSaveStorage.CreateDefault(), LoadSpec(tuning));
        }

        public static StorySaveSlotSpec ReadSpec(string text, string sourceName)
        {
            // スロットの数を読み違えてもセーブそのものはできるよう、既定の数で続けて誤りの場所をログに残す。
            return TuningAssets.ReadOr(
                text, sourceName, StorySaveSlotJson.Parse, StorySaveSlotSpec.Default, message => Debug.LogError($"{LogTag} {message}; using the built-in defaults"));
        }

        private static StorySaveSlotSpec LoadSpec(TextAsset tuning)
        {
            var source = TuningAssets.Read(tuning, StorySaveSlotJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }
    }
}
