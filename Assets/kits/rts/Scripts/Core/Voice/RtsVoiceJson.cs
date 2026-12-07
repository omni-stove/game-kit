using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // Resources/Rts/voice.json。班と返事の調整値と、言語ごとの文法と読みを 1 つのファイルに書く。
    // 言語ごとの文法は VoiceGrammarJson と同じ項目で書く。core の Voice/<言語>/grammar に分けないのは、班や目印の読みと文法を同じ場所で直させるため。
    public static class RtsVoiceJson
    {
        public const string ResourceName = "voice";

        public const string SquadsItem = "squads";
        public const string LanguagesItem = "languages";
        public const string MaxCountItem = "maxCount";
        public const string ReplyGapSecondsItem = "replyGapSeconds";
        public const string AlertRepeatSecondsItem = "alertRepeatSeconds";
        public const string AcceptedKeyItem = "acceptedKey";
        public const string ArrivedKeyItem = "arrivedKey";
        public const string UnderAttackKeyItem = "underAttackKey";
        public const string RefusedKeyPrefixItem = "refusedKeyPrefix";
        public const string CommanderKeyItem = "commanderKey";

        public const string NumberItem = "number";

        public const string UnitsItem = "units";
        public const string BuildingsItem = "buildings";
        public const string LandmarksItem = "landmarks";
        public const string AllSquadsItem = "allSquads";
        public const string LastSquadItem = "lastSquad";
        public const string LastTargetItem = "lastTarget";
        public const string LastBuildingItem = "lastBuilding";
        public const string NumbersItem = "numbers";

        public const string ReadingItem = "reading";
        public const string AliasesItem = "aliases";

        private const string _kind = "rts voice JSON";

        private static readonly string[] _readingItems =
        {
            SquadsItem, UnitsItem, BuildingsItem, LandmarksItem, AllSquadsItem, LastSquadItem, LastTargetItem, LastBuildingItem, NumbersItem,
        };

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            SquadsItem, LanguagesItem, MaxCountItem, ReplyGapSecondsItem, AlertRepeatSecondsItem,
            AcceptedKeyItem, ArrivedKeyItem, UnderAttackKeyItem, RefusedKeyPrefixItem, CommanderKeyItem,
        };

        public static IReadOnlyList<string> SquadItemNames { get; } = new[] { RtsJson.IdItem, NumberItem, RtsJson.NameKeyItem };

        public static IReadOnlyList<string> LanguageItemNames { get; } = Concat(VoiceGrammarJson.ItemNames, _readingItems);

        public static IReadOnlyList<string> ReadingItemNames { get; } = new[] { RtsJson.IdItem, ReadingItem, AliasesItem };

        public static IReadOnlyList<string> ReferenceItemNames { get; } = new[] { ReadingItem, AliasesItem };

        // ユニットと建物の一覧を受け取り、読みを書いた種類が一覧に無ければ、このファイルの場所を添えて断る。
        // 目印はマップごとに違うので、ここでは確かめない。マップに無い目印の読みは使われないだけになる。
        public static RtsVoiceSpec Parse(string text, string sourceName, Catalog<UnitSpec> units, Catalog<BuildingSpec> buildings)
        {
            _ = units ?? throw new ArgumentNullException(nameof(units));
            _ = buildings ?? throw new ArgumentNullException(nameof(buildings));

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var squads = SpecJsonReader.ReadList(fields, SquadsItem, SquadItemNames, ReadSquad);
                var languages = SpecJsonReader.ReadList(fields, LanguagesItem, LanguageItemNames, entry => ReadLanguage(entry, units, buildings));
                var maxCount = fields.ReadInt(MaxCountItem, RtsVoiceSpec.DefaultMaxCount);
                var replyGap = fields.ReadFloat(ReplyGapSecondsItem, RtsVoiceSpec.DefaultReplyGapSeconds);
                var alertRepeat = fields.ReadFloat(AlertRepeatSecondsItem, RtsVoiceSpec.DefaultAlertRepeatSeconds);
                var accepted = fields.ReadString(AcceptedKeyItem, RtsVoiceSpec.DefaultAcceptedKey);
                var arrived = fields.ReadString(ArrivedKeyItem, RtsVoiceSpec.DefaultArrivedKey);
                var underAttack = fields.ReadString(UnderAttackKeyItem, RtsVoiceSpec.DefaultUnderAttackKey);
                var refusedPrefix = fields.ReadString(RefusedKeyPrefixItem, RtsVoiceSpec.DefaultRefusedKeyPrefix);
                var commander = fields.ReadString(CommanderKeyItem, RtsVoiceSpec.DefaultCommanderKey);
                return SpecJsonReader.Build(
                    fields,
                    ItemNames,
                    () => new RtsVoiceSpec(squads, languages, maxCount, replyGap, alertRepeat, accepted, arrived, underAttack, refusedPrefix, commander));
            });
        }

        // 読めなければ声の命令の無い既定値に戻す。声が使えなくても、マウスでは遊べるよう止めずに続け、誤りは problems に残す。
        public static RtsVoiceSpec Read(ContentSource source, Content content, ICollection<string> problems)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            _ = problems ?? throw new ArgumentNullException(nameof(problems));

            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return RtsVoiceSpec.Default;
            }

            try
            {
                return Parse(source.Text, source.Name, content.Units, content.Buildings);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return RtsVoiceSpec.Default;
            }
        }

        private static SquadSpec ReadSquad(ServerDataJson.Fields fields)
        {
            return new SquadSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ToInt(fields.ItemPath(NumberItem), fields.Require(NumberItem)),
                fields.ReadString(RtsJson.NameKeyItem, null));
        }

        private static RtsVoiceLanguage ReadLanguage(ServerDataJson.Fields fields, Catalog<UnitSpec> units, Catalog<BuildingSpec> buildings)
        {
            var grammar = ReadGrammar(fields);
            var squads = SpecJsonReader.ReadList(fields, SquadsItem, ReadingItemNames, ReadReading);
            var unitReadings = SpecJsonReader.ReadList(fields, UnitsItem, ReadingItemNames, entry => Known(entry, ReadReading(entry), units));
            var buildingReadings = SpecJsonReader.ReadList(fields, BuildingsItem, ReadingItemNames, entry => Known(entry, ReadReading(entry), buildings));
            var landmarks = SpecJsonReader.ReadList(fields, LandmarksItem, ReadingItemNames, ReadReading);
            var all = ReadReference(fields, AllSquadsItem, VoiceSlots.AllId);
            var lastSquad = ReadReference(fields, LastSquadItem, VoiceSlots.LastId);
            var lastTarget = ReadReference(fields, LastTargetItem, VoiceSlots.LastId);
            var lastBuilding = ReadReference(fields, LastBuildingItem, VoiceSlots.LastId);
            var numbers = SpecJsonReader.ReadStrings(fields, NumbersItem);
            return new RtsVoiceLanguage(grammar, squads, unitReadings, buildingReadings, landmarks, all, lastSquad, lastTarget, lastBuilding, numbers);
        }

        private static VoiceGrammar ReadGrammar(ServerDataJson.Fields fields)
        {
            var language = SpecJsonReader.RequireText(fields, VoiceGrammarJson.LanguageItem);
            var words = SpecJsonReader.ReadList(fields, VoiceGrammarJson.WordsItem, VoiceGrammarJson.WordItemNames, ReadWord);
            fields.Require(VoiceGrammarJson.IntentsItem);
            var intents = SpecJsonReader.ReadList(fields, VoiceGrammarJson.IntentsItem, VoiceGrammarJson.IntentItemNames, ReadIntent);
            var threshold = fields.ReadFloat(VoiceGrammarJson.ThresholdItem, VoiceGrammar.DefaultThreshold);
            var margin = fields.ReadFloat(VoiceGrammarJson.AmbiguityMarginItem, VoiceGrammar.DefaultAmbiguityMargin);
            var nearSoundCost = fields.ReadFloat(VoiceGrammarJson.NearSoundCostItem, VoiceGrammar.DefaultNearSoundCost);
            var maxTextLength = fields.ReadInt(VoiceGrammarJson.MaxTextLengthItem, VoiceGrammar.DefaultMaxTextLength);
            return SpecJsonReader.Build(
                fields, VoiceGrammarJson.ItemNames, () => new VoiceGrammar(language, intents, words, threshold, margin, nearSoundCost, maxTextLength));
        }

        private static VoiceWordSpec ReadWord(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, VoiceGrammarJson.IdItem);
            entry.Require(VoiceGrammarJson.FormsItem);
            return new VoiceWordSpec(id, SpecJsonReader.ReadStrings(entry, VoiceGrammarJson.FormsItem));
        }

        private static VoiceIntentSpec ReadIntent(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, VoiceGrammarJson.IdItem);
            var slots = SpecJsonReader.ReadList(entry, VoiceGrammarJson.SlotsItem, VoiceGrammarJson.SlotItemNames, ReadSlot);
            entry.Require(VoiceGrammarJson.PatternsItem);
            var patterns = SpecJsonReader.ReadStrings(entry, VoiceGrammarJson.PatternsItem);
            if (!VoiceSlots.IsIntent(id.Trim()))
            {
                throw entry.Rejected(
                    entry.ItemPath(VoiceGrammarJson.IdItem), "the intent '" + id + "' is not an rts voice command (known: " + string.Join(", ", VoiceSlots.Intents) + ")");
            }

            return new VoiceIntentSpec(id, slots, patterns);
        }

        private static VoiceSlotSpec ReadSlot(ServerDataJson.Fields entry)
        {
            var slot = new VoiceSlotSpec(
                SpecJsonReader.RequireText(entry, VoiceGrammarJson.IdItem),
                entry.ReadString(VoiceGrammarJson.ValuesItem, null),
                entry.ReadBool(VoiceGrammarJson.RequiredItem, true));
            if (!VoiceSlots.IsValues(slot.ValuesId))
            {
                var item = entry.Has(VoiceGrammarJson.ValuesItem) ? VoiceGrammarJson.ValuesItem : VoiceGrammarJson.IdItem;
                throw entry.Rejected(
                    entry.ItemPath(item), "the slot takes '" + slot.ValuesId + "', which the rts does not fill (known: " + string.Join(", ", VoiceSlots.Values) + ")");
            }

            return slot;
        }

        private static VoiceCandidate ReadReading(ServerDataJson.Fields entry)
        {
            return new VoiceCandidate(
                SpecJsonReader.RequireText(entry, RtsJson.IdItem),
                SpecJsonReader.RequireText(entry, ReadingItem),
                SpecJsonReader.ReadStrings(entry, AliasesItem));
        }

        private static VoiceCandidate ReadReference(ServerDataJson.Fields fields, string name, string id)
        {
            var entry = fields.Object(name, ReferenceItemNames);
            if (entry == null)
            {
                return null;
            }

            return SpecJsonReader.Build(
                entry,
                ReferenceItemNames,
                () => new VoiceCandidate(id, SpecJsonReader.RequireText(entry, ReadingItem), SpecJsonReader.ReadStrings(entry, AliasesItem)));
        }

        private static VoiceCandidate Known<T>(ServerDataJson.Fields entry, VoiceCandidate candidate, Catalog<T> catalog)
            where T : class
        {
            if (!catalog.Contains(candidate.Id))
            {
                throw entry.Rejected(entry.ItemPath(RtsJson.IdItem), "'" + candidate.Id + "' is not in the " + catalog.What);
            }

            return candidate;
        }

        private static string[] Concat(IReadOnlyList<string> first, IReadOnlyList<string> second)
        {
            var list = new List<string>(first);
            list.AddRange(second);
            return list.ToArray();
        }
    }
}
