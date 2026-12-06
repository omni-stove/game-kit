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
            if (text == null)
            {
                return StorySaveSlotSpec.Default;
            }

            try
            {
                return StorySaveSlotJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // スロットの数を読み違えてもセーブそのものはできるよう、既定の数で続けて誤りの場所をログに残す。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return StorySaveSlotSpec.Default;
            }
        }

        private static StorySaveSlotSpec LoadSpec(TextAsset tuning)
        {
            var asset = tuning != null ? tuning : Resources.Load<TextAsset>(StorySaveSlotJson.ResourcePath);
            return ReadSpec(asset != null ? asset.text : null, asset != null ? asset.name : StorySaveSlotJson.ResourcePath);
        }
    }
}
