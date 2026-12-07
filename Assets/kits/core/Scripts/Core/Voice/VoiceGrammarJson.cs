using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class VoiceGrammarJson
    {
        // 言語ごとに Resources/Voice/<言語コード>/grammar に置く。
        public const string ResourceFolder = "Voice";
        public const string ResourceName = "grammar";

        public const string LanguageItem = "language";
        public const string IntentsItem = "intents";
        public const string WordsItem = "words";
        public const string ThresholdItem = "threshold";
        public const string AmbiguityMarginItem = "ambiguityMargin";
        public const string NearSoundCostItem = "nearSoundCost";
        public const string MaxTextLengthItem = "maxTextLength";

        public const string IdItem = "id";
        public const string FormsItem = "forms";
        public const string SlotsItem = "slots";
        public const string PatternsItem = "patterns";
        public const string ValuesItem = "values";
        public const string RequiredItem = "required";

        private const string _kind = "voice grammar JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            LanguageItem, IntentsItem, WordsItem, ThresholdItem, AmbiguityMarginItem, NearSoundCostItem, MaxTextLengthItem,
        };

        public static IReadOnlyList<string> WordItemNames { get; } = new[] { IdItem, FormsItem };

        public static IReadOnlyList<string> IntentItemNames { get; } = new[] { IdItem, SlotsItem, PatternsItem };

        public static IReadOnlyList<string> SlotItemNames { get; } = new[] { IdItem, ValuesItem, RequiredItem };

        public static string ResourcePath(GameLanguage language)
        {
            return ResourceFolder + "/" + GameLanguages.Code(language) + "/" + ResourceName;
        }

        public static VoiceGrammar Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => Read(fields));
        }

        // 文法を別の JSON の中に書くゲームは、その場所の項目から読む。
        // 一覧を渡すと、ゲームが動かせない命令や埋められない枠の値を、書いた項目の場所と知っている一覧を添えて読み込みで断る。
        public static VoiceGrammar Read(
            ServerDataJson.Fields fields, IReadOnlyCollection<string> knownIntents = null, IReadOnlyCollection<string> knownValues = null)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var language = SpecJsonReader.RequireText(fields, LanguageItem);
            var words = SpecJsonReader.ReadList(fields, WordsItem, WordItemNames, ReadWord);
            fields.Require(IntentsItem);
            var intents = SpecJsonReader.ReadList(fields, IntentsItem, IntentItemNames, entry => ReadIntent(entry, knownIntents, knownValues));
            var threshold = fields.ReadFloat(ThresholdItem, VoiceGrammar.DefaultThreshold);
            var margin = fields.ReadFloat(AmbiguityMarginItem, VoiceGrammar.DefaultAmbiguityMargin);
            var nearSoundCost = fields.ReadFloat(NearSoundCostItem, VoiceGrammar.DefaultNearSoundCost);
            var maxTextLength = fields.ReadInt(MaxTextLengthItem, VoiceGrammar.DefaultMaxTextLength);
            return SpecJsonReader.Build(
                fields, ItemNames, () => new VoiceGrammar(language, intents, words, threshold, margin, nearSoundCost, maxTextLength));
        }

        private static VoiceWordSpec ReadWord(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            entry.Require(FormsItem);
            var forms = SpecJsonReader.ReadStrings(entry, FormsItem);
            return new VoiceWordSpec(id, forms);
        }

        private static VoiceIntentSpec ReadIntent(
            ServerDataJson.Fields entry, IReadOnlyCollection<string> knownIntents, IReadOnlyCollection<string> knownValues)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var slots = SpecJsonReader.ReadList(entry, SlotsItem, SlotItemNames, slot => ReadSlot(slot, knownValues));
            entry.Require(PatternsItem);
            var patterns = SpecJsonReader.ReadStrings(entry, PatternsItem);
            if (knownIntents != null && !Contains(knownIntents, id.Trim()))
            {
                throw entry.Rejected(
                    entry.ItemPath(IdItem), "the intent '" + id + "' is not a known voice command (known: " + string.Join(", ", knownIntents) + ")");
            }

            return new VoiceIntentSpec(id, slots, patterns);
        }

        private static VoiceSlotSpec ReadSlot(ServerDataJson.Fields entry, IReadOnlyCollection<string> knownValues)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var values = entry.ReadString(ValuesItem, null);
            var required = entry.ReadBool(RequiredItem, true);
            var slot = new VoiceSlotSpec(id, values, required);
            if (knownValues != null && !Contains(knownValues, slot.ValuesId))
            {
                var item = entry.Has(ValuesItem) ? ValuesItem : IdItem;
                throw entry.Rejected(
                    entry.ItemPath(item), "the slot takes '" + slot.ValuesId + "', which the game does not fill (known: " + string.Join(", ", knownValues) + ")");
            }

            return slot;
        }

        private static bool Contains(IReadOnlyCollection<string> known, string id)
        {
            foreach (var name in known)
            {
                if (string.Equals(name, id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
