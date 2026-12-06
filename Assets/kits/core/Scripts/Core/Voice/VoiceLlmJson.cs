using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 文法で決まらなかった文を LLM に回すときの、要求と応答の JSON。
    // 要求には文と、選んでよい命令と枠の候補だけを書き、応答は命令と枠の値の Id だけを受け取る。
    // 応答は LLM が作った文なので信じず、文法の照合と同じく知らない命令・枠・候補を断る。
    public static class VoiceLlmJson
    {
        public const int RequestVersion = 1;

        public const string VersionItem = "version";
        public const string LanguageItem = "language";
        public const string TextItem = "text";
        public const string IntentsItem = "intents";
        public const string WordsItem = "words";
        public const string ValuesItem = "values";
        public const string IdItem = "id";
        public const string SlotsItem = "slots";
        public const string PatternsItem = "patterns";
        public const string RequiredItem = "required";
        public const string FormsItem = "forms";
        public const string CandidatesItem = "candidates";
        public const string ReadingItem = "reading";
        public const string AliasesItem = "aliases";

        public const string IntentItem = "intent";
        public const string ConfidenceItem = "confidence";

        private const string _responseKind = "voice LLM response";
        private const string _responseSource = "(LLM response)";

        public static IReadOnlyList<string> ResponseItemNames { get; } = new[] { IntentItem, SlotsItem, ConfidenceItem };

        public static string WriteRequest(string text, VoiceGrammar grammar, VoiceCandidates candidates)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (grammar == null)
            {
                throw new ArgumentNullException(nameof(grammar));
            }

            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, RequestVersion);
            writer.String(LanguageItem, grammar.Language.Code);
            writer.String(TextItem, text);

            writer.BeginArray(IntentsItem);
            foreach (var intent in grammar.Intents)
            {
                writer.BeginElement();
                writer.String(IdItem, intent.Id);
                writer.BeginArray(SlotsItem);
                foreach (var slot in intent.Slots)
                {
                    writer.BeginElement();
                    writer.String(IdItem, slot.Id);
                    writer.String(ValuesItem, slot.ValuesId);
                    writer.Bool(RequiredItem, slot.Required);
                    writer.EndObject();
                }

                writer.EndArray();
                var patterns = new List<string>(intent.Patterns.Count);
                foreach (var pattern in intent.Patterns)
                {
                    patterns.Add(pattern.Source);
                }

                writer.StringArray(PatternsItem, patterns);
                writer.EndObject();
            }

            writer.EndArray();

            writer.BeginArray(WordsItem);
            foreach (var word in grammar.Words)
            {
                writer.BeginElement();
                writer.String(IdItem, word.Id);
                writer.StringArray(FormsItem, word.Forms);
                writer.EndObject();
            }

            writer.EndArray();

            // 文法の枠が使う種類の候補だけを書き、ゲームが他の用途で登録した候補は LLM に渡さない。
            writer.BeginArray(ValuesItem);
            foreach (var valuesId in grammar.ValuesIds())
            {
                writer.BeginElement();
                writer.String(IdItem, valuesId);
                writer.BeginArray(CandidatesItem);
                foreach (var candidate in candidates.Get(valuesId))
                {
                    writer.BeginElement();
                    writer.String(IdItem, candidate.Id);
                    writer.String(ReadingItem, candidate.Reading);
                    writer.StringArray(AliasesItem, candidate.Aliases);
                    writer.EndObject();
                }

                writer.EndArray();
                writer.EndObject();
            }

            writer.EndArray();
            return writer.Finish();
        }

        // 応答が壊れていても例外にせず、InvalidResponse で断った結果を返す。
        public static VoiceMatch ReadResponse(string response, string text, VoiceGrammar grammar, VoiceCandidates candidates)
        {
            if (response == null)
            {
                throw new ArgumentNullException(nameof(response));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (grammar == null)
            {
                throw new ArgumentNullException(nameof(grammar));
            }

            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            var said = VoiceText.Normalize(text);
            JsonNode root;
            try
            {
                root = ServerDataJson.ParseDocument(response, _responseSource, _responseKind);
            }
            catch (ServerDataJsonException)
            {
                return Refused(VoiceRefusal.InvalidResponse, said);
            }

            if (root.Kind != JsonNodeKind.Object)
            {
                return Refused(VoiceRefusal.InvalidResponse, said);
            }

            JsonNode intentNode = null;
            JsonNode slotsNode = null;
            JsonNode confidenceNode = null;
            foreach (var member in root.Members)
            {
                switch (member.Key)
                {
                    case IntentItem:
                        intentNode = member.Value;
                        break;
                    case SlotsItem:
                        slotsNode = member.Value;
                        break;
                    case ConfidenceItem:
                        confidenceNode = member.Value;
                        break;
                    default:
                        return Refused(VoiceRefusal.InvalidResponse, said);
                }
            }

            if (!TryReadConfidence(confidenceNode, out var confidence))
            {
                return Refused(VoiceRefusal.InvalidResponse, said);
            }

            if (intentNode == null || intentNode.Kind == JsonNodeKind.Null
                || (intentNode.Kind == JsonNodeKind.String && string.IsNullOrWhiteSpace(intentNode.Text)))
            {
                return Refused(VoiceRefusal.UnknownPhrase, said);
            }

            if (intentNode.Kind != JsonNodeKind.String)
            {
                return Refused(VoiceRefusal.InvalidResponse, said);
            }

            var intent = grammar.FindIntent(intentNode.Text);
            if (intent == null)
            {
                return Refused(VoiceRefusal.UnknownIntent, said);
            }

            if (slotsNode != null && slotsNode.Kind != JsonNodeKind.Object && slotsNode.Kind != JsonNodeKind.Null)
            {
                return Refused(VoiceRefusal.InvalidResponse, said);
            }

            var given = new Dictionary<string, string>(StringComparer.Ordinal);
            if (slotsNode != null && slotsNode.Kind == JsonNodeKind.Object)
            {
                foreach (var member in slotsNode.Members)
                {
                    if (member.Value.Kind == JsonNodeKind.Null)
                    {
                        continue;
                    }

                    if (member.Value.Kind != JsonNodeKind.String)
                    {
                        return Refused(VoiceRefusal.InvalidResponse, said);
                    }

                    given.Add(member.Key, member.Value.Text);
                }
            }

            var values = new List<VoiceSlotValue>();
            foreach (var pair in given)
            {
                if (intent.FindSlot(pair.Key) == null)
                {
                    return Refused(VoiceRefusal.UnknownSlot, said, intent.Id, pair.Key);
                }
            }

            foreach (var slot in intent.Slots)
            {
                if (!given.TryGetValue(slot.Id, out var candidateId))
                {
                    continue;
                }

                if (candidates.Find(slot.ValuesId, candidateId) == null)
                {
                    return VoiceMatch.Refused(VoiceMatchSource.Llm, VoiceRefusal.UnknownValue, said, intent.Id, values, slot.Id);
                }

                values.Add(new VoiceSlotValue(slot.Id, candidateId, 1f));
            }

            foreach (var slot in intent.Slots)
            {
                if (slot.Required && !given.ContainsKey(slot.Id))
                {
                    return VoiceMatch.Refused(VoiceMatchSource.Llm, VoiceRefusal.MissingSlot, said, intent.Id, values, slot.Id);
                }
            }

            return VoiceMatch.Accepted(VoiceMatchSource.Llm, said, intent.Id, values, confidence);
        }

        private static bool TryReadConfidence(JsonNode node, out float confidence)
        {
            confidence = 1f;
            if (node == null)
            {
                return true;
            }

            if (node.Kind != JsonNodeKind.Number
                || !float.TryParse(node.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out confidence))
            {
                return false;
            }

            return confidence >= 0f && confidence <= 1f;
        }

        private static VoiceMatch Refused(VoiceRefusal refusal, string said, string intentId = null, string slotId = null)
        {
            return VoiceMatch.Refused(VoiceMatchSource.Llm, refusal, said, intentId, null, slotId);
        }
    }
}
