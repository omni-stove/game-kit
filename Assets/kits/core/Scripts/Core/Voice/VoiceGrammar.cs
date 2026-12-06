using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 1 つの言語の命令の文法。言語ごとに別の JSON に書き、遊ぶ言語のものを VoiceMatcher に渡す。
    public sealed class VoiceGrammar
    {
        public const float DefaultThreshold = 0.75f;
        public const float DefaultAmbiguityMargin = 0.05f;
        public const float DefaultNearSoundCost = 0.5f;
        public const int DefaultMaxTextLength = 64;

        // 枠の分け方を全部試すので、長い文ほど試す数が増える。上限を大きくしすぎないよう、ここで抑える。
        public const int MaxTextLengthLimit = 256;

        public VoiceGrammar(
            string language,
            IReadOnlyList<VoiceIntentSpec> intents,
            IReadOnlyList<VoiceWordSpec> words = null,
            float threshold = DefaultThreshold,
            float ambiguityMargin = DefaultAmbiguityMargin,
            float nearSoundCost = DefaultNearSoundCost,
            int maxTextLength = DefaultMaxTextLength)
        {
            if (language == null || !GameLanguage.IsValidCode(language))
            {
                throw new ArgumentException(nameof(language) + " must be a language code such as ja or en: '" + language + "'", nameof(language));
            }

            Language = new GameLanguage(language);
            if (intents == null)
            {
                throw new ArgumentNullException(nameof(intents));
            }

            if (intents.Count == 0)
            {
                throw new ArgumentException(nameof(intents) + " must not be empty", nameof(intents));
            }

            Words = Array.AsReadOnly(SpecLists.UniqueById(words ?? Array.Empty<VoiceWordSpec>(), word => word.Id, nameof(words)));
            Intents = Array.AsReadOnly(SpecLists.UniqueById(intents, intent => intent.Id, nameof(intents)));
            foreach (var intent in Intents)
            {
                foreach (var pattern in intent.Patterns)
                {
                    foreach (var wordId in pattern.WordIds)
                    {
                        if (FindWord(wordId) == null)
                        {
                            throw new ArgumentException(
                                nameof(intents) + ": the pattern '" + pattern.Source + "' of the intent '" + intent.Id + "' names the word '" + wordId + "', which is not in words",
                                nameof(intents));
                        }
                    }
                }
            }

            Threshold = SpecGuard.Fraction(threshold, nameof(threshold));
            if (Threshold <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(threshold), threshold, nameof(threshold) + " must be greater than 0");
            }

            AmbiguityMargin = SpecGuard.Fraction(ambiguityMargin, nameof(ambiguityMargin));
            NearSoundCost = SpecGuard.Fraction(nearSoundCost, nameof(nearSoundCost));
            MaxTextLength = SpecGuard.AtLeast(maxTextLength, 1, nameof(maxTextLength));
            if (MaxTextLength > MaxTextLengthLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTextLength), maxTextLength, nameof(maxTextLength) + " must be at most " + MaxTextLengthLimit);
            }
        }

        public GameLanguage Language { get; }

        public IReadOnlyList<VoiceIntentSpec> Intents { get; }

        public IReadOnlyList<VoiceWordSpec> Words { get; }

        // 候補と照らした近さがこれ以上なら、その候補を言ったとみなす。
        public float Threshold { get; }

        // 一番近い候補と、近さの差がこれ以下の候補が他にもあれば、どれか決めずに断る。
        public float AmbiguityMargin { get; }

        // 濁点・小書き・伸ばす音だけが違う字を、別の字に比べてどれだけ近いとみなすか。0 なら同じ字、1 なら別の字と同じ。
        public float NearSoundCost { get; }

        // そろえた後の文字数がこれより長い文は照らさずに断る。
        public int MaxTextLength { get; }

        public VoiceIntentSpec FindIntent(string intentId)
        {
            return SpecLists.FindById(Intents, intent => intent.Id, intentId);
        }

        public VoiceWordSpec FindWord(string wordId)
        {
            return SpecLists.FindById(Words, word => word.Id, wordId);
        }

        // 文法の枠が使う候補の種類。Id の順に並べて返す。
        public IReadOnlyList<string> ValuesIds()
        {
            var ids = new List<string>();
            foreach (var intent in Intents)
            {
                foreach (var slot in intent.Slots)
                {
                    if (!ids.Contains(slot.ValuesId))
                    {
                        ids.Add(slot.ValuesId);
                    }
                }
            }

            ids.Sort(StringComparer.Ordinal);
            return ids.AsReadOnly();
        }
    }
}
