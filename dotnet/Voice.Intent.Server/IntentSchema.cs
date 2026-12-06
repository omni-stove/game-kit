using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using GameKit.Core;

namespace Voice.Intent.Server
{
    // Claude API の構造化した出力に渡す JSON Schema。命令と候補の Id を enum に並べ、要求に無い Id を LLM が書けないようにする。
    // それでも応答は VoiceLlmJson.ReadResponse で確かめる。枠ごとに命令を分けた形は Schema では書き切れず、枠の取り違えまでは防げないため。
    internal static class IntentSchema
    {
        public static JsonObject Build(VoiceLlmRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            var intentIds = new List<string>();
            var slotIds = new List<string>();
            var slotCandidates = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var intent in request.Grammar.Intents)
            {
                intentIds.Add(intent.Id);
                foreach (var slot in intent.Slots)
                {
                    if (!slotCandidates.TryGetValue(slot.Id, out var ids))
                    {
                        ids = new List<string>();
                        slotCandidates.Add(slot.Id, ids);
                        slotIds.Add(slot.Id);
                    }

                    foreach (var candidate in request.Candidates.Get(slot.ValuesId))
                    {
                        if (!ids.Contains(candidate.Id))
                        {
                            ids.Add(candidate.Id);
                        }
                    }
                }
            }

            var slotProperties = new JsonObject();
            var requiredSlots = new JsonArray();
            foreach (var slotId in slotIds)
            {
                slotProperties[slotId] = OneOfOrNull(slotCandidates[slotId]);
                requiredSlots.Add(slotId);
            }

            return new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    [VoiceLlmJson.IntentItem] = OneOfOrNull(intentIds),
                    [VoiceLlmJson.SlotsItem] = new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = slotProperties,
                        ["required"] = requiredSlots,
                        ["additionalProperties"] = false,
                    },
                    [VoiceLlmJson.ConfidenceItem] = new JsonObject { ["type"] = "number" },
                },
                ["required"] = new JsonArray(VoiceLlmJson.IntentItem, VoiceLlmJson.SlotsItem, VoiceLlmJson.ConfidenceItem),
                ["additionalProperties"] = false,
            };
        }

        // 候補が 1 つも無い枠は null しか書けないようにする。空の enum は Schema として断られるため。
        private static JsonObject OneOfOrNull(List<string> ids)
        {
            var none = new JsonObject { ["type"] = "null" };
            if (ids.Count == 0)
            {
                return none;
            }

            var values = new JsonArray();
            foreach (var id in ids)
            {
                values.Add(id);
            }

            return new JsonObject
            {
                ["anyOf"] = new JsonArray(new JsonObject { ["type"] = "string", ["enum"] = values }, none),
            };
        }
    }
}
