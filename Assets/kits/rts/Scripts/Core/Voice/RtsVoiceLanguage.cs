using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 1 つの言語の声の命令。文法と、班・ユニット・建物・目印の読み、全軍と「さっきの」「あれ」を指す言い方、数の言い方を持つ。
    // 読みを表示名から作らないのは、表示名は画面の文言で、声の照合に使う形とは別に直したいため。
    public sealed class RtsVoiceLanguage
    {
        private static readonly IReadOnlyList<VoiceCandidate> _none = Array.Empty<VoiceCandidate>();
        private static readonly IReadOnlyList<string> _noNumbers = Array.Empty<string>();

        public RtsVoiceLanguage(
            VoiceGrammar grammar,
            IReadOnlyList<VoiceCandidate> squads = null,
            IReadOnlyList<VoiceCandidate> units = null,
            IReadOnlyList<VoiceCandidate> buildings = null,
            IReadOnlyList<VoiceCandidate> landmarks = null,
            VoiceCandidate allSquads = null,
            VoiceCandidate lastSquad = null,
            VoiceCandidate lastTarget = null,
            VoiceCandidate lastBuilding = null,
            IReadOnlyList<string> numbers = null)
        {
            Grammar = grammar ?? throw new ArgumentNullException(nameof(grammar));
            foreach (var intent in grammar.Intents)
            {
                if (!VoiceSlots.IsIntent(intent.Id))
                {
                    throw new ArgumentException(
                        "the intent '" + intent.Id + "' is not an rts voice command (known: " + string.Join(", ", VoiceSlots.Intents) + ")", nameof(grammar));
                }

                foreach (var slot in intent.Slots)
                {
                    if (!VoiceSlots.IsValues(slot.ValuesId))
                    {
                        throw new ArgumentException(
                            "the slot '" + slot.Id + "' of the intent '" + intent.Id + "' takes '" + slot.ValuesId + "', which the rts does not fill (known: "
                            + string.Join(", ", VoiceSlots.Values) + ")",
                            nameof(grammar));
                    }
                }
            }

            Squads = Copy(squads, nameof(squads));
            Units = Copy(units, nameof(units));
            Buildings = Copy(buildings, nameof(buildings));
            Landmarks = Copy(landmarks, nameof(landmarks));
            AllSquads = Reserved(allSquads, VoiceSlots.AllId, nameof(allSquads));
            LastSquad = Reserved(lastSquad, VoiceSlots.LastId, nameof(lastSquad));
            LastTarget = Reserved(lastTarget, VoiceSlots.LastId, nameof(lastTarget));
            LastBuilding = Reserved(lastBuilding, VoiceSlots.LastId, nameof(lastBuilding));

            var numberList = new List<string>();
            foreach (var number in numbers ?? _noNumbers)
            {
                if (number == null || VoiceText.Normalize(number).Length == 0)
                {
                    throw new ArgumentException(nameof(numbers) + " must not contain null or a word without a letter or digit", nameof(numbers));
                }

                numberList.Add(number);
            }

            Numbers = numberList.AsReadOnly();
        }

        public VoiceGrammar Grammar { get; }

        public GameLanguage Language => Grammar.Language;

        // 班の読み。Id は SquadSpec の Id。
        public IReadOnlyList<VoiceCandidate> Squads { get; }

        // ユニットの種類の読み。Id は UnitSpec の Id。作るユニットと、見えている敵の種類に使う。
        public IReadOnlyList<VoiceCandidate> Units { get; }

        // 建物の種類の読み。Id は BuildingSpec の Id。作る場所と、見えている敵の建物に使う。
        public IReadOnlyList<VoiceCandidate> Buildings { get; }

        // マップの目印の読みをこの言語で替えるもの。Id は LandmarkSpec の Id で、無い目印はマップに書いた読みで呼ぶ。
        public IReadOnlyList<VoiceCandidate> Landmarks { get; }

        // 「全軍」のように、陣営のユニット全部を指す言い方。null なら言えない。
        public VoiceCandidate AllSquads { get; }

        // 「さっきの班」のように、直前に選んだか話した班を指す言い方。
        public VoiceCandidate LastSquad { get; }

        // 「あれ」「そこ」のように、直前に指したか話した目印や相手を指す言い方。
        public VoiceCandidate LastTarget { get; }

        // 「あそこ」のように、直前に選んだか話した建物を指す言い方。
        public VoiceCandidate LastBuilding { get; }

        // 1 から順に並べた数の言い方 ("one"、"two" など)。数字はこれと別にいつでも言える。
        public IReadOnlyList<string> Numbers { get; }

        public VoiceCandidate FindSquad(string squadId)
        {
            return SpecLists.FindById(Squads, candidate => candidate.Id, squadId);
        }

        public VoiceCandidate FindUnit(string unitId)
        {
            return SpecLists.FindById(Units, candidate => candidate.Id, unitId);
        }

        public VoiceCandidate FindBuilding(string buildingId)
        {
            return SpecLists.FindById(Buildings, candidate => candidate.Id, buildingId);
        }

        public VoiceCandidate FindLandmark(string landmarkId)
        {
            return SpecLists.FindById(Landmarks, candidate => candidate.Id, landmarkId);
        }

        private static IReadOnlyList<VoiceCandidate> Copy(IReadOnlyList<VoiceCandidate> candidates, string paramName)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return _none;
            }

            var copy = SpecLists.UniqueById(candidates, candidate => candidate.Id, paramName);
            foreach (var candidate in copy)
            {
                if (VoiceSlots.IsReserved(candidate.Id))
                {
                    throw new ArgumentException(paramName + " must not use the id '" + candidate.Id + "', which starts with '" + VoiceSlots.ReservedMark + "'", paramName);
                }
            }

            return Array.AsReadOnly(copy);
        }

        private static VoiceCandidate Reserved(VoiceCandidate candidate, string id, string paramName)
        {
            if (candidate == null)
            {
                return null;
            }

            if (candidate.Id != id)
            {
                throw new ArgumentException(paramName + " must have the id '" + id + "', but has '" + candidate.Id + "'", paramName);
            }

            return candidate;
        }
    }
}
