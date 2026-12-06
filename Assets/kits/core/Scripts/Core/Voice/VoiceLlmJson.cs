using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 文法で決まらなかった文を LLM に回すときの、要求と応答の JSON。
    // 要求には文と、選んでよい命令と枠の候補だけを書き、応答は命令と枠の値の Id だけを受け取る。
    // 応答は LLM が作った文なので信じず、文法の照合と同じく知らない命令・枠・候補を断る。
    // 中継は同じ検証で断ったとき、断った理由を refusal に書いて返すので、応答はその形も受け取る。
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

        // 中継が応答を確かめて断ったときに、断った理由と枠をゲームに渡す項目。LLM には書かせない。
        public const string RefusalItem = "refusal";
        public const string SlotItem = "slot";

        private const string _requestKind = "voice LLM request";
        private const string _responseKind = "voice LLM response";
        private const string _responseSource = "(LLM response)";

        public static IReadOnlyList<string> RequestItemNames { get; } = new[] { VersionItem, LanguageItem, TextItem, IntentsItem, WordsItem, ValuesItem };

        public static IReadOnlyList<string> RequestIntentItemNames { get; } = new[] { IdItem, SlotsItem, PatternsItem };

        public static IReadOnlyList<string> RequestSlotItemNames { get; } = new[] { IdItem, ValuesItem, RequiredItem };

        public static IReadOnlyList<string> RequestWordItemNames { get; } = new[] { IdItem, FormsItem };

        public static IReadOnlyList<string> RequestValuesItemNames { get; } = new[] { IdItem, CandidatesItem };

        public static IReadOnlyList<string> RequestCandidateItemNames { get; } = new[] { IdItem, ReadingItem, AliasesItem };

        public static IReadOnlyList<string> ResponseItemNames { get; } = new[] { IntentItem, SlotsItem, ConfidenceItem, RefusalItem, SlotItem };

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

        // 中継が要求を読む。ゲームが送った文法と候補を組み直し、形の誤りは項目の場所付きの TuningJsonException で断る。
        public static VoiceLlmRequest ReadRequest(string json, string sourceName)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            return SpecJsonReader.Read(json, sourceName, _requestKind, RequestItemNames, fields =>
            {
                var version = fields.ToInt(fields.ItemPath(VersionItem), fields.Require(VersionItem));
                if (version != RequestVersion)
                {
                    throw fields.Rejected(
                        fields.ItemPath(VersionItem),
                        "version " + version.ToString(CultureInfo.InvariantCulture) + " is not supported; expected "
                        + RequestVersion.ToString(CultureInfo.InvariantCulture));
                }

                var text = SpecJsonReader.RequireText(fields, TextItem);
                var said = VoiceText.Normalize(text);
                if (said.Length == 0)
                {
                    throw fields.Rejected(fields.ItemPath(TextItem), "the text has no letter or digit");
                }

                // 文法の文字数の上限は、LLM に送る量と費用の上限も兼ねる。それより長い文はゲームも送らない。
                if (said.Length > VoiceGrammar.MaxTextLengthLimit)
                {
                    throw fields.Rejected(
                        fields.ItemPath(TextItem),
                        "the text is " + said.Length.ToString(CultureInfo.InvariantCulture) + " characters after normalizing; at most "
                        + VoiceGrammar.MaxTextLengthLimit.ToString(CultureInfo.InvariantCulture) + " are allowed");
                }

                var language = SpecJsonReader.RequireText(fields, LanguageItem);
                var words = SpecJsonReader.ReadList(fields, WordsItem, RequestWordItemNames, ReadRequestWord);
                fields.Require(IntentsItem);
                var intents = SpecJsonReader.ReadList(fields, IntentsItem, RequestIntentItemNames, ReadRequestIntent);
                var grammar = SpecJsonReader.Build(fields, RequestItemNames, () => new VoiceGrammar(language, intents, words));

                var candidates = new VoiceCandidates();
                var sets = SpecJsonReader.ReadList(fields, ValuesItem, RequestValuesItemNames, ReadRequestValues);
                if (sets != null)
                {
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    for (var i = 0; i < sets.Count; i++)
                    {
                        if (!seen.Add(sets[i].Key))
                        {
                            throw fields.Rejected(fields.ElementPath(ValuesItem, i), "the values '" + sets[i].Key + "' are listed twice");
                        }

                        candidates.Set(sets[i].Key, sets[i].Value);
                    }
                }

                return new VoiceLlmRequest(text, grammar, candidates);
            });
        }

        // 中継がゲームに返す応答。決まった命令は LLM の応答と同じ形で、断ったときは断った理由と命令と枠を書く。
        public static string WriteResponse(VoiceMatch match)
        {
            if (match == null)
            {
                throw new ArgumentNullException(nameof(match));
            }

            var writer = new JsonWriter();
            if (!match.IsAccepted)
            {
                writer.String(RefusalItem, match.Refusal.ToString());
                if (match.IntentId != null)
                {
                    writer.String(IntentItem, match.IntentId);
                }

                if (match.SlotId != null)
                {
                    writer.String(SlotItem, match.SlotId);
                }

                return writer.Finish();
            }

            writer.String(IntentItem, match.IntentId);
            writer.BeginObject(SlotsItem);
            foreach (var slot in match.Slots)
            {
                writer.String(slot.SlotId, slot.CandidateId);
            }

            writer.EndObject();
            writer.Float(ConfidenceItem, match.Confidence);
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
            JsonNode refusalNode = null;
            JsonNode slotNode = null;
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
                    case RefusalItem:
                        refusalNode = member.Value;
                        break;
                    case SlotItem:
                        slotNode = member.Value;
                        break;
                    default:
                        return Refused(VoiceRefusal.InvalidResponse, said);
                }
            }

            if (refusalNode != null || slotNode != null)
            {
                return ReadRefusal(refusalNode, intentNode, slotNode, slotsNode, confidenceNode, said, grammar);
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

        // 中継が書いた断りも信じきらず、知らない理由や文法に無い命令なら InvalidResponse にする。
        private static VoiceMatch ReadRefusal(
            JsonNode refusalNode, JsonNode intentNode, JsonNode slotNode, JsonNode slotsNode, JsonNode confidenceNode, string said, VoiceGrammar grammar)
        {
            if (refusalNode == null || refusalNode.Kind != JsonNodeKind.String || slotsNode != null || confidenceNode != null
                || !TryParseRefusal(refusalNode.Text, out var refusal))
            {
                return Refused(VoiceRefusal.InvalidResponse, said);
            }

            string intentId = null;
            if (intentNode != null)
            {
                if (intentNode.Kind != JsonNodeKind.String || grammar.FindIntent(intentNode.Text) == null)
                {
                    return Refused(VoiceRefusal.InvalidResponse, said);
                }

                intentId = intentNode.Text;
            }

            string slotId = null;
            if (slotNode != null)
            {
                if (slotNode.Kind != JsonNodeKind.String || string.IsNullOrWhiteSpace(slotNode.Text))
                {
                    return Refused(VoiceRefusal.InvalidResponse, said);
                }

                slotId = slotNode.Text;
            }

            return Refused(refusal, said, intentId, slotId);
        }

        private static VoiceWordSpec ReadRequestWord(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            entry.Require(FormsItem);
            return new VoiceWordSpec(id, SpecJsonReader.ReadStrings(entry, FormsItem));
        }

        private static VoiceIntentSpec ReadRequestIntent(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var slots = SpecJsonReader.ReadList(entry, SlotsItem, RequestSlotItemNames, ReadRequestSlot);
            entry.Require(PatternsItem);
            return new VoiceIntentSpec(id, slots, SpecJsonReader.ReadStrings(entry, PatternsItem));
        }

        private static VoiceSlotSpec ReadRequestSlot(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            return new VoiceSlotSpec(id, entry.ReadString(ValuesItem, null), entry.ReadBool(RequiredItem, true));
        }

        private static KeyValuePair<string, IReadOnlyList<VoiceCandidate>> ReadRequestValues(ServerDataJson.Fields entry)
        {
            var id = SpecLists.Id(SpecJsonReader.RequireText(entry, IdItem), IdItem);
            var list = SpecJsonReader.ReadList(entry, CandidatesItem, RequestCandidateItemNames, ReadRequestCandidate);
            var checkedList = SpecLists.UniqueById(
                (IReadOnlyList<VoiceCandidate>)list ?? Array.Empty<VoiceCandidate>(), candidate => candidate.Id, CandidatesItem);
            return new KeyValuePair<string, IReadOnlyList<VoiceCandidate>>(id, checkedList);
        }

        private static VoiceCandidate ReadRequestCandidate(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var reading = SpecJsonReader.RequireText(entry, ReadingItem);
            return new VoiceCandidate(id, reading, SpecJsonReader.ReadStrings(entry, AliasesItem));
        }

        // Enum.TryParse は数字の文字列も通すので、名前だけを受ける。
        private static bool TryParseRefusal(string name, out VoiceRefusal refusal)
        {
            foreach (VoiceRefusal value in Enum.GetValues(typeof(VoiceRefusal)))
            {
                if (value != VoiceRefusal.None && string.Equals(value.ToString(), name, StringComparison.Ordinal))
                {
                    refusal = value;
                    return true;
                }
            }

            refusal = VoiceRefusal.None;
            return false;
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
