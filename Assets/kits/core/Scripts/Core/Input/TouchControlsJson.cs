using System.Collections.Generic;

namespace GameKit.Core
{
    public static class TouchControlsJson
    {
        public const string ResourcePath = "Tuning/touch-controls";

        public const string SticksItem = "sticks";
        public const string ButtonsItem = "buttons";

        public const string IdItem = "id";
        public const string ActionItem = "action";
        public const string XItem = "x";
        public const string YItem = "y";
        public const string RadiusItem = "radius";
        public const string DeadzoneItem = "deadzone";
        public const string ControlPathItem = "controlPath";

        private const string _kind = "touch controls JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { SticksItem, ButtonsItem };

        public static IReadOnlyList<string> StickItemNames { get; } = new[] { IdItem, ActionItem, XItem, YItem, RadiusItem, DeadzoneItem, ControlPathItem };

        public static IReadOnlyList<string> ButtonItemNames { get; } = new[] { IdItem, ActionItem, XItem, YItem, RadiusItem, ControlPathItem };

        public static TouchControlsSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var sticks = SpecJsonReader.ReadList(fields, SticksItem, StickItemNames, ReadStick);
                var buttons = SpecJsonReader.ReadList(fields, ButtonsItem, ButtonItemNames, ReadButton);
                return SpecJsonReader.Build(fields, ItemNames, () => new TouchControlsSpec(
                    (IReadOnlyList<TouchStickSpec>)sticks ?? TouchControlsSpec.DefaultSticks,
                    (IReadOnlyList<TouchButtonSpec>)buttons ?? TouchControlsSpec.DefaultButtons));
            });
        }

        private static TouchStickSpec ReadStick(ServerDataJson.Fields entry)
        {
            return new TouchStickSpec(
                SpecJsonReader.RequireText(entry, IdItem),
                SpecJsonReader.RequireText(entry, ActionItem),
                RequireFloat(entry, XItem),
                RequireFloat(entry, YItem),
                entry.ReadFloat(RadiusItem, TouchStickSpec.DefaultRadius),
                entry.ReadFloat(DeadzoneItem, TouchStickSpec.DefaultDeadzone),
                entry.ReadString(ControlPathItem, null));
        }

        private static TouchButtonSpec ReadButton(ServerDataJson.Fields entry)
        {
            return new TouchButtonSpec(
                SpecJsonReader.RequireText(entry, IdItem),
                SpecJsonReader.RequireText(entry, ActionItem),
                RequireFloat(entry, XItem),
                RequireFloat(entry, YItem),
                entry.ReadFloat(RadiusItem, TouchButtonSpec.DefaultRadius),
                entry.ReadString(ControlPathItem, null));
        }

        // 置き場所には機種を問わず良い既定が無いので、書き忘れを既定の場所で黙って埋めずに断る。
        private static float RequireFloat(ServerDataJson.Fields entry, string name)
        {
            return entry.ToFloat(entry.ItemPath(name), entry.Require(name));
        }
    }
}
