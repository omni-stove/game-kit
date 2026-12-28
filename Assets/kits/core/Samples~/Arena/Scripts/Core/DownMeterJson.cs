using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // ダウン値の調整値 (DownMeterSpec) を、単独の JSON としても、ほかの調整値の JSON の中の 1 つのオブジェクトとしても読む。
    public static class DownMeterJson
    {
        public const string DownMaxItem = "downMax";
        public const string DecayPerSecondItem = "decayPerSecond";
        public const string DownedSecondsItem = "downedSeconds";
        public const string GetUpInvulnerableSecondsItem = "getUpInvulnerableSeconds";

        private const string _kind = "down meter JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { DownMaxItem, DecayPerSecondItem, DownedSecondsItem, GetUpInvulnerableSecondsItem };

        public static DownMeterSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, ReadFields);
        }

        // 項目が無ければ既定の DownMeterSpec.Default を返す。
        public static DownMeterSpec Read(ServerDataJson.Fields parent, string name)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var fields = parent.Object(name, ItemNames);
            return fields == null ? DownMeterSpec.Default : ReadFields(fields);
        }

        // fields は ItemNames を知っている項目として作っておく。
        public static DownMeterSpec ReadFields(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var downMax = fields.ReadFloat(DownMaxItem, DownMeterSpec.DefaultDownMax);
            var decay = fields.ReadFloat(DecayPerSecondItem, DownMeterSpec.DefaultDecayPerSecond);
            var downed = fields.ReadFloat(DownedSecondsItem, DownMeterSpec.DefaultDownedSeconds);
            var invulnerable = fields.ReadFloat(GetUpInvulnerableSecondsItem, DownMeterSpec.DefaultGetUpInvulnerableSeconds);
            return SpecJsonReader.Build(fields, ItemNames, () => new DownMeterSpec(downMax, decay, downed, invulnerable));
        }
    }
}
