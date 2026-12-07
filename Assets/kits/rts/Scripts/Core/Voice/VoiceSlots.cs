using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // 声の文法 (Resources/Rts/voice.json) の命令と枠の Id。命令の Id から、出す RTS の命令が決まる。
    public static class VoiceSlots
    {
        public const string MoveIntent = "move";
        public const string AttackIntent = "attack";
        public const string PatrolIntent = "patrol";
        public const string HoldIntent = "hold";
        public const string StopIntent = "stop";
        public const string RetreatIntent = "retreat";
        public const string ProduceIntent = "produce";

        // 班の作業員を、言った目印 (無ければ班の居る所) にいちばん近い、見たことのある資源の置き場へ採りに行かせる。
        public const string GatherIntent = "gather";

        // 枠の値の種類。班・目印か対象・建物・ユニット・数。
        public const string Squad = "squad";
        public const string Target = "target";
        public const string Building = "building";
        public const string Unit = "unit";
        public const string Count = "count";

        // 班や対象の Id と取り違えないよう、全軍と「さっきの」を表す候補の Id はこの字で始める。
        public const char ReservedMark = '@';
        public const string AllId = "@all";
        public const string LastId = "@last";

        // 目印か対象の枠では、目印・ユニットの種類・建物の種類を 1 つの候補の並びに入れるので、Id に種類を付けて分ける。
        public const string LandmarkPrefix = "landmark:";
        public const string UnitPrefix = "unit:";
        public const string BuildingPrefix = "building:";

        public static readonly IReadOnlyList<string> Intents = Array.AsReadOnly(new[]
        {
            MoveIntent, AttackIntent, PatrolIntent, HoldIntent, StopIntent, RetreatIntent, ProduceIntent, GatherIntent,
        });

        public static readonly IReadOnlyList<string> Values = Array.AsReadOnly(new[] { Squad, Target, Building, Unit, Count });

        public static bool IsReserved(string id)
        {
            return id != null && id.Length > 0 && id[0] == ReservedMark;
        }

        public static bool IsIntent(string id)
        {
            foreach (var intent in Intents)
            {
                if (intent == id)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsValues(string id)
        {
            foreach (var values in Values)
            {
                if (values == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
