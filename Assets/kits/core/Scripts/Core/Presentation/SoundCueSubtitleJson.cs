using System.Collections.Generic;

namespace GameKit.Core
{
    public static class SoundCueSubtitleJson
    {
        public const string ResourcePath = "Tuning/sound-cue-subtitles";

        public const string KindsItem = "kinds";
        public const string FarDistanceItem = "farDistance";
        public const string FarTextKeyItem = "farTextKey";
        public const string DirectionTextKeyPrefixItem = "directionTextKeyPrefix";

        public const string IdItem = "id";
        public const string TextKeyItem = "textKey";

        private const string _kind = "sound cue subtitle JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { KindsItem, FarDistanceItem, FarTextKeyItem, DirectionTextKeyPrefixItem };

        public static IReadOnlyList<string> KindItemNames { get; } = new[] { IdItem, TextKeyItem };

        public static SoundCueSubtitleSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var kinds = SpecJsonReader.ReadList(fields, KindsItem, KindItemNames, ReadKind);
                var farDistance = fields.ReadFloat(FarDistanceItem, SoundCueSubtitleSpec.DefaultFarDistance);
                var farTextKey = fields.ReadString(FarTextKeyItem, SoundCueSubtitleSpec.DefaultFarTextKey);
                var prefix = fields.ReadString(DirectionTextKeyPrefixItem, SoundCueSubtitleSpec.DefaultDirectionTextKeyPrefix);
                return SpecJsonReader.Build(fields, ItemNames, () => new SoundCueSubtitleSpec(kinds, farDistance, farTextKey, prefix));
            });
        }

        // 種類ごとのキーに既定は無いので、両方を書かせる。
        private static SoundCueSubtitleKind ReadKind(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var textKey = SpecJsonReader.RequireText(entry, TextKeyItem);
            return new SoundCueSubtitleKind(id, textKey);
        }
    }
}
