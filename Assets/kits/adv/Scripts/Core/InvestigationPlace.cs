using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class InvestigationPlace
    {
        public InvestigationPlace(
            string placeId,
            IReadOnlyList<InvestigationSpot> spots = null,
            IReadOnlyList<InvestigationPerson> people = null,
            IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            PlaceId = SpecLists.Id(placeId, nameof(placeId));
            Spots = Array.AsReadOnly(SpecLists.UniqueById(SpecLists.Copy(spots, nameof(spots)), s => s.Id, nameof(spots)));
            People = Array.AsReadOnly(SpecLists.UniqueById(SpecLists.Copy(people, nameof(people)), p => p.CharacterId, nameof(people)));
            Conditions = SpecLists.Copy(conditions, nameof(conditions));
        }

        // places.json の場所の Id
        public string PlaceId { get; }

        // 後に書いたものほど上に重なる。
        public IReadOnlyList<InvestigationSpot> Spots { get; }

        public IReadOnlyList<InvestigationPerson> People { get; }

        // すべて満たすあいだだけ移れる。調査の最初の場所には、満たさなくても始めにいる。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }

        public InvestigationSpot FindSpot(string id)
        {
            return SpecLists.FindById(Spots, s => s.Id, id);
        }

        public InvestigationPerson FindPerson(string characterId)
        {
            return SpecLists.FindById(People, p => p.CharacterId, characterId);
        }
    }
}
