using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 場所を移り、調べる所を調べ、人物に話を聞いて、終える条件を満たしたら次の段階へ進む。
    // ゲームは StageTypeSets.Default.With(new InvestigationStageType()) で足す。
    public sealed class InvestigationStageType : IStageType
    {
        public const string InvestigationId = "investigation";

        public const string PlacesItem = "places";
        public const string RequiredEvidenceItem = "requiredEvidence";
        public const string RequiredFlagsItem = "requiredFlags";
        public const string EvidenceRevisionsItem = "evidenceRevisions";
        public const string FlagPrefixItem = "flagPrefix";

        public const string PlaceIdItem = "placeId";
        public const string ConditionsItem = StoryCommands.ConditionsItem;
        public const string SpotsItem = "spots";
        public const string PeopleItem = "people";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string XItem = "x";
        public const string YItem = "y";
        public const string WidthItem = "width";
        public const string HeightItem = "height";
        public const string ScriptIdItem = "scriptId";
        public const string AgainScriptIdItem = "againScriptId";

        public const string CharacterIdItem = "characterId";
        public const string TopicsItem = "topics";
        public const string NameKeyItem = "nameKey";

        public const string EvidenceIdItem = "evidenceId";
        public const string DescriptionKeyItem = "descriptionKey";

        private static readonly string[] _itemNames = { PlacesItem, RequiredEvidenceItem, RequiredFlagsItem, EvidenceRevisionsItem, FlagPrefixItem };

        private readonly StoryFlagRules _rules;

        // rules は JSON の条件に書ける比べ方。事件の CaseCatalog.Rules と同じものを渡す。
        public InvestigationStageType(StoryFlagRules rules = null)
        {
            _rules = rules ?? StoryFlagRules.Default;
        }

        public static IReadOnlyList<string> PlaceItemNames { get; } = new[] { PlaceIdItem, ConditionsItem, SpotsItem, PeopleItem };

        public static IReadOnlyList<string> SpotItemNames { get; } =
            new[] { IdItem, XItem, YItem, WidthItem, HeightItem, ScriptIdItem, AgainScriptIdItem, ConditionsItem };

        public static IReadOnlyList<string> PersonItemNames { get; } = new[] { CharacterIdItem, ConditionsItem, TopicsItem };

        public static IReadOnlyList<string> TopicItemNames { get; } = new[] { IdItem, NameKeyItem, ScriptIdItem, AgainScriptIdItem, ConditionsItem };

        public static IReadOnlyList<string> RevisionItemNames { get; } = new[] { EvidenceIdItem, NameKeyItem, DescriptionKeyItem, ConditionsItem };

        public string Id => InvestigationId;

        public IReadOnlyList<string> ItemNames => _itemNames;

        public object Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            fields.Require(PlacesItem);
            var places = SpecJsonReader.ReadList(fields, PlacesItem, PlaceItemNames, ReadPlace);
            var requiredEvidence = SpecJsonReader.ReadStrings(fields, RequiredEvidenceItem);
            var requiredFlags = StoryCommands.ReadConditions(fields, RequiredFlagsItem, _rules);
            var revisions = SpecJsonReader.ReadList(fields, EvidenceRevisionsItem, RevisionItemNames, ReadRevision);
            var flagPrefix = fields.ReadString(FlagPrefixItem, null);
            return new InvestigationStage(places, requiredEvidence, requiredFlags, revisions, flagPrefix);
        }

        public void Check(StageCheck check)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var data = check.Data<InvestigationStage>();
            var catalog = check.Catalog;
            foreach (var place in data.Places)
            {
                CheckPlace(check, place);
            }

            foreach (var evidenceId in data.RequiredEvidence)
            {
                if (!catalog.HasEvidence(evidenceId))
                {
                    throw check.Fail(RequiredEvidenceItem, "requires the unknown evidence '" + evidenceId + "'");
                }
            }

            CheckConditions(check, RequiredFlagsItem, "the requirement", data.RequiredFlags);
            foreach (var revision in data.EvidenceRevisions)
            {
                if (!catalog.HasEvidence(revision.EvidenceId))
                {
                    throw check.Fail(EvidenceRevisionsItem, "revises the unknown evidence '" + revision.EvidenceId + "'");
                }

                CheckConditions(check, EvidenceRevisionsItem, "the revision of evidence '" + revision.EvidenceId + "'", revision.Conditions);
            }
        }

        public IStageRun Begin(StageSpec stage, CaseProgress progress, int position)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var check = new StageCheck(stage, progress.Content.Catalog);
            Check(check);
            return new InvestigationRun(stage, check.Data<InvestigationStage>(), progress, position);
        }

        private static void CheckPlace(StageCheck check, InvestigationPlace place)
        {
            var catalog = check.Catalog;
            var where = "place '" + place.PlaceId + "'";
            if (catalog.FindPlace(place.PlaceId) == null)
            {
                throw check.Fail(PlacesItem, "investigates the unknown place '" + place.PlaceId + "'");
            }

            CheckConditions(check, PlacesItem, where, place.Conditions);
            foreach (var spot in place.Spots)
            {
                var what = where + " spot '" + spot.Id + "'";
                CheckScript(check, what, spot.ScriptId);
                CheckScript(check, what, spot.AgainScriptId);
                CheckConditions(check, PlacesItem, what, spot.Conditions);
            }

            foreach (var person in place.People)
            {
                var who = where + " person '" + person.CharacterId + "'";
                if (catalog.FindCharacter(person.CharacterId) == null)
                {
                    throw check.Fail(PlacesItem, where + " has the unknown character '" + person.CharacterId + "'");
                }

                CheckConditions(check, PlacesItem, who, person.Conditions);
                foreach (var topic in person.Topics)
                {
                    var what = who + " topic '" + topic.Id + "'";
                    CheckScript(check, what, topic.ScriptId);
                    CheckScript(check, what, topic.AgainScriptId);
                    CheckConditions(check, PlacesItem, what, topic.Conditions);
                }
            }
        }

        private static void CheckScript(StageCheck check, string what, string scriptId)
        {
            if (scriptId.Length > 0 && check.Catalog.Scripts.Find(scriptId) == null)
            {
                throw check.Fail(PlacesItem, what + " runs the unknown script '" + scriptId + "'");
            }
        }

        private static void CheckConditions(StageCheck check, string item, string what, IReadOnlyList<StoryFlagCondition> conditions)
        {
            var unknown = InvestigationLists.UnknownComparison(conditions, check.Catalog.Rules);
            if (unknown != null)
            {
                throw check.Fail(item, what + " compares with the unknown key '" + unknown + "'");
            }
        }

        private InvestigationPlace ReadPlace(ServerDataJson.Fields entry)
        {
            var placeId = SpecJsonReader.RequireText(entry, PlaceIdItem);
            var conditions = StoryCommands.ReadConditions(entry, ConditionsItem, _rules);
            var spots = SpecJsonReader.ReadList(entry, SpotsItem, SpotItemNames, ReadSpot);
            var people = SpecJsonReader.ReadList(entry, PeopleItem, PersonItemNames, ReadPerson);
            return new InvestigationPlace(placeId, spots, people, conditions);
        }

        private InvestigationSpot ReadSpot(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var x = entry.ToFloat(entry.ItemPath(XItem), entry.Require(XItem));
            var y = entry.ToFloat(entry.ItemPath(YItem), entry.Require(YItem));
            var width = entry.ToFloat(entry.ItemPath(WidthItem), entry.Require(WidthItem));
            var height = entry.ToFloat(entry.ItemPath(HeightItem), entry.Require(HeightItem));
            var scriptId = SpecJsonReader.RequireText(entry, ScriptIdItem);
            var againScriptId = entry.ReadString(AgainScriptIdItem, null);
            var conditions = StoryCommands.ReadConditions(entry, ConditionsItem, _rules);
            return new InvestigationSpot(id, new InvestigationArea(x, y, width, height), scriptId, againScriptId, conditions);
        }

        private InvestigationPerson ReadPerson(ServerDataJson.Fields entry)
        {
            var characterId = SpecJsonReader.RequireText(entry, CharacterIdItem);
            var conditions = StoryCommands.ReadConditions(entry, ConditionsItem, _rules);
            var topics = SpecJsonReader.ReadList(entry, TopicsItem, TopicItemNames, ReadTopic);
            return new InvestigationPerson(characterId, topics, conditions);
        }

        private InvestigationTopic ReadTopic(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var nameKey = SpecJsonReader.RequireText(entry, NameKeyItem);
            var scriptId = SpecJsonReader.RequireText(entry, ScriptIdItem);
            var againScriptId = entry.ReadString(AgainScriptIdItem, null);
            var conditions = StoryCommands.ReadConditions(entry, ConditionsItem, _rules);
            return new InvestigationTopic(id, nameKey, scriptId, againScriptId, conditions);
        }

        private EvidenceRevision ReadRevision(ServerDataJson.Fields entry)
        {
            var evidenceId = SpecJsonReader.RequireText(entry, EvidenceIdItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            var descriptionKey = entry.ReadString(DescriptionKeyItem, null);
            var conditions = StoryCommands.ReadConditions(entry, ConditionsItem, _rules);
            return new EvidenceRevision(evidenceId, nameKey, descriptionKey, conditions);
        }
    }
}
