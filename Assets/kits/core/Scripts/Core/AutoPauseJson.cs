using System.Collections.Generic;

namespace GameKit.Core
{
    public static class AutoPauseJson
    {
        public const string ResourcePath = "Tuning/auto-pause";

        public const string OnFocusLostItem = "onFocusLost";
        public const string OnAppSuspendedItem = "onAppSuspended";
        public const string OnControllerLostItem = "onControllerLost";

        private const string _kind = "auto pause JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { OnFocusLostItem, OnAppSuspendedItem, OnControllerLostItem };

        public static AutoPauseSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var onFocusLost = fields.ReadBool(OnFocusLostItem, AutoPauseSpec.DefaultOnFocusLost);
                var onAppSuspended = fields.ReadBool(OnAppSuspendedItem, AutoPauseSpec.DefaultOnAppSuspended);
                var onControllerLost = fields.ReadBool(OnControllerLostItem, AutoPauseSpec.DefaultOnControllerLost);
                return SpecJsonReader.Build(fields, ItemNames, () => new AutoPauseSpec(onFocusLost, onAppSuspended, onControllerLost));
            });
        }
    }
}
