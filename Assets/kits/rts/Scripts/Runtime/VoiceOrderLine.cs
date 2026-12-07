using System;
using System.Globalization;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using Rts.Core;

namespace Rts.Runtime
{
    // 声の命令の結果を、声の欄に出す短い 1 行にする。名前は種類や目印の nameKey で引き、nameKey が無ければ声の読みを出す。
    public static class VoiceOrderLine
    {
        // 受けた命令。どの班が・どこへ (生産なら何を・どこで・いくつ) を文言キーの {0}〜{4} に入れる。
        public static string Accepted(VoiceCommander commander, VoiceMatch match, VoiceOrderResult result, VoiceHudKeys keys, TextLookup text)
        {
            _ = commander ?? throw new ArgumentNullException(nameof(commander));
            _ = match ?? throw new ArgumentNullException(nameof(match));
            _ = result ?? throw new ArgumentNullException(nameof(result));
            _ = keys ?? throw new ArgumentNullException(nameof(keys));
            _ = text ?? throw new ArgumentNullException(nameof(text));

            var produce = result.IntentId == VoiceSlots.ProduceIntent;
            var squad = produce ? string.Empty : SquadName(commander, result.SquadId, keys, text);
            var target = produce ? string.Empty : TargetName(commander, match.ValueOf(VoiceSlots.Target), keys, text);
            var unitId = match.ValueOf(VoiceSlots.Unit);
            var unit = unitId == null ? string.Empty : UnitName(commander, unitId, text);
            var building = BuildingName(commander, result, match.ValueOf(VoiceSlots.Building), text);
            var count = result.Produced > 0 ? result.Produced.ToString(CultureInfo.InvariantCulture) : string.Empty;
            return text.Format(keys.OrderPrefix + (result.IntentId ?? string.Empty), squad, target, unit, building, count);
        }

        public static string Refused(VoiceOrderRefusal refusal, VoiceHudKeys keys, TextLookup text)
        {
            _ = keys ?? throw new ArgumentNullException(nameof(keys));
            _ = text ?? throw new ArgumentNullException(nameof(text));
            return text.Get(keys.RefusedPrefix + VoiceOrderRefusals.KeyOf(refusal));
        }

        // 命令まで届かなかったとき。reasonKey は VoiceCommandOutcomes.KeyOf か VoiceHeard.MatchEndedKey。
        public static string NotHeard(string reasonKey, VoiceHudKeys keys, TextLookup text)
        {
            _ = reasonKey ?? throw new ArgumentNullException(nameof(reasonKey));
            _ = keys ?? throw new ArgumentNullException(nameof(keys));
            _ = text ?? throw new ArgumentNullException(nameof(text));
            return text.Get(keys.HeardPrefix + reasonKey);
        }

        private static string SquadName(VoiceCommander commander, string squadId, VoiceHudKeys keys, TextLookup text)
        {
            if (squadId == null)
            {
                return text.Get(keys.AllSquads);
            }

            var spec = commander.Squads.Find(squadId);
            if (spec != null && spec.NameKey.Length > 0)
            {
                return text.Get(spec.NameKey);
            }

            return commander.Language.FindSquad(squadId)?.Reading ?? squadId;
        }

        private static string TargetName(VoiceCommander commander, string value, VoiceHudKeys keys, TextLookup text)
        {
            if (value == null)
            {
                return string.Empty;
            }

            var game = commander.Game;
            if (value == VoiceSlots.LastId)
            {
                return DescribeTarget(commander, commander.LastTarget, keys, text);
            }

            if (value.StartsWith(VoiceSlots.LandmarkPrefix, StringComparison.Ordinal)
                && game.Map.TryFindLandmark(value.Substring(VoiceSlots.LandmarkPrefix.Length), out var landmark))
            {
                return LandmarkName(landmark, text);
            }

            if (value.StartsWith(VoiceSlots.UnitPrefix, StringComparison.Ordinal))
            {
                return UnitName(commander, value.Substring(VoiceSlots.UnitPrefix.Length), text);
            }

            if (value.StartsWith(VoiceSlots.BuildingPrefix, StringComparison.Ordinal))
            {
                return BuildingTypeName(commander, value.Substring(VoiceSlots.BuildingPrefix.Length), text);
            }

            return text.Get(keys.LastTarget);
        }

        // 「あれ」で指した先。目印のマスなら目印の名前、相手ならその種類の名前を出す。
        private static string DescribeTarget(VoiceCommander commander, OrderTarget target, VoiceHudKeys keys, TextLookup text)
        {
            var game = commander.Game;
            if (target.Kind == OrderTargetKind.Point)
            {
                var cell = Cell.Containing(target.Point);
                foreach (var landmark in game.Map.Landmarks)
                {
                    if (landmark.Cell == cell)
                    {
                        return LandmarkName(landmark, text);
                    }
                }
            }
            else if (target.Kind == OrderTargetKind.Entity)
            {
                if (game.TryFindUnit(target.EntityId, out var unit))
                {
                    return UnitName(commander, unit.TypeId, text);
                }

                if (game.TryFindBuilding(target.EntityId, out var building))
                {
                    return BuildingTypeName(commander, building.TypeId, text);
                }
            }

            return text.Get(keys.LastTarget);
        }

        private static string LandmarkName(LandmarkSpec landmark, TextLookup text)
        {
            if (landmark.NameKey.Length > 0)
            {
                return text.Get(landmark.NameKey);
            }

            return landmark.Reading.Length > 0 ? landmark.Reading : landmark.Id;
        }

        private static string UnitName(VoiceCommander commander, string typeId, TextLookup text)
        {
            if (commander.Game.Content.Units.TryFind(typeId, out var spec) && spec.NameKey.Length > 0)
            {
                return text.Get(spec.NameKey);
            }

            return commander.Language.FindUnit(typeId)?.Reading ?? typeId;
        }

        private static string BuildingTypeName(VoiceCommander commander, string typeId, TextLookup text)
        {
            if (commander.Game.Content.Buildings.TryFind(typeId, out var spec) && spec.NameKey.Length > 0)
            {
                return text.Get(spec.NameKey);
            }

            return commander.Language.FindBuilding(typeId)?.Reading ?? typeId;
        }

        // 生産では、実際に列に入れた建物の名前を出す。「さっきの建物」と言ったときも、どこで作るかが分かるようにするため。
        private static string BuildingName(VoiceCommander commander, VoiceOrderResult result, string value, TextLookup text)
        {
            if (result.BuildingId != 0 && commander.Game.TryFindBuilding(result.BuildingId, out var building))
            {
                return BuildingTypeName(commander, building.TypeId, text);
            }

            return value == null || VoiceSlots.IsReserved(value) ? string.Empty : BuildingTypeName(commander, value, text);
        }
    }
}
