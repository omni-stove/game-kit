using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class InvestigationPerson
    {
        public InvestigationPerson(string characterId, IReadOnlyList<InvestigationTopic> topics = null, IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            CharacterId = SpecLists.Id(characterId, nameof(characterId));
            Topics = Array.AsReadOnly(SpecLists.UniqueById(SpecLists.Copy(topics, nameof(topics)), t => t.Id, nameof(topics)));
            Conditions = SpecLists.Copy(conditions, nameof(conditions));
        }

        // characters.json の人物の Id
        public string CharacterId { get; }

        public IReadOnlyList<InvestigationTopic> Topics { get; }

        // すべて満たすあいだだけその場所にいる。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }

        public InvestigationTopic FindTopic(string id)
        {
            return SpecLists.FindById(Topics, t => t.Id, id);
        }
    }
}
