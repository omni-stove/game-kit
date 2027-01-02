using System.Collections.Generic;

namespace GameKit.Core
{
    // 書いたページの並びを既定の項目と混ぜないのは、2D のキットが視野角などの要らない項目を消せるようにするため。
    public static class SettingsMenuJson
    {
        public const string ResourcePath = "Tuning/settings-menu";

        public const string TimeModeItem = "timeMode";
        public const string SuspendMapsItem = "suspendMaps";
        public const string KeepEnabledItem = "keepEnabled";
        public const string PagesItem = "pages";
        public const string PageItem = "page";
        public const string ItemsItem = "items";
        public const string IdItem = "id";
        public const string LabelKeyItem = "labelKey";
        public const string KindItem = "kind";
        public const string TargetItem = "target";
        public const string StepItem = "step";
        public const string IrreversibleItem = "irreversible";

        private const string _kind = "settings menu JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { TimeModeItem, SuspendMapsItem, KeepEnabledItem, PagesItem };

        public static IReadOnlyList<string> PageItemNames { get; } = new[] { PageItem, ItemsItem };

        public static IReadOnlyList<string> EntryItemNames { get; } = new[] { IdItem, LabelKeyItem, KindItem, TargetItem, StepItem, IrreversibleItem };

        public static SettingsMenuSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var timeMode = fields.ReadEnum(TimeModeItem, SettingsMenuSpec.DefaultTimeMode);
                var suspendMaps = SpecJsonReader.ReadStrings(fields, SuspendMapsItem);
                var keepEnabled = SpecJsonReader.ReadStrings(fields, KeepEnabledItem);
                var pages = SpecJsonReader.ReadList(fields, PagesItem, PageItemNames, ReadPage);
                return SpecJsonReader.Build(fields, ItemNames, () => new SettingsMenuSpec(pages, timeMode, suspendMaps, keepEnabled));
            });
        }

        private static SettingsMenuPageSpec ReadPage(ServerDataJson.Fields fields)
        {
            var page = fields.ToEnum<SettingsMenuPage>(fields.ItemPath(PageItem), fields.Require(PageItem));
            var items = SpecJsonReader.ReadUniqueList(fields, ItemsItem, EntryItemNames, ReadItem, item => item.Id, "item of the page", MissingList.Required);
            return new SettingsMenuPageSpec(page, items);
        }

        private static SettingsMenuItem ReadItem(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var labelKey = SpecJsonReader.RequireText(fields, LabelKeyItem);
            var kind = fields.ToEnum<SettingsMenuItemKind>(fields.ItemPath(KindItem), fields.Require(KindItem));
            if (kind != SettingsMenuItemKind.Command && fields.Has(IrreversibleItem))
            {
                throw fields.Rejected(
                    fields.ItemPath(IrreversibleItem), "only a " + nameof(SettingsMenuItemKind.Command) + " item asks before it runs; leave the item out");
            }

            switch (kind)
            {
                case SettingsMenuItemKind.Open:
                    NoStep(fields, kind);
                    return SettingsMenuItem.Open(id, labelKey, Target<SettingsMenuPage>(fields));
                case SettingsMenuItemKind.Volume:
                    return SettingsMenuItem.Volume(id, labelKey, Target<VolumeChannel>(fields), fields.ReadInt(StepItem, SettingsMenuSpec.DefaultVolumeStep));
                case SettingsMenuItemKind.Mute:
                    NoStep(fields, kind);
                    return SettingsMenuItem.Mute(id, labelKey, Target<VolumeChannel>(fields));
                case SettingsMenuItemKind.Control:
                    var control = Target<ControlValue>(fields);
                    return SettingsMenuItem.ControlItem(id, labelKey, control, fields.ReadInt(StepItem, SettingsMenuSpec.DefaultStepOf(control)));
                case SettingsMenuItemKind.Accessibility:
                    return SettingsMenuItem.AccessibilityItem(
                        id, labelKey, Target<AccessibilityValue>(fields), fields.ReadInt(StepItem, SettingsMenuSpec.DefaultAccessibilityStep));
                case SettingsMenuItemKind.Toggle:
                    NoStep(fields, kind);
                    return SettingsMenuItem.Toggle(id, labelKey, Target<SettingsMenuToggle>(fields));
                case SettingsMenuItemKind.Binding:
                    throw fields.Rejected(
                        fields.ItemPath(KindItem),
                        "single bindings come from the input actions; write one " + nameof(SettingsMenuItemKind.Bindings) + " item where the list goes");
            }

            NoStep(fields, kind);
            NoTarget(fields, kind);
            switch (kind)
            {
                case SettingsMenuItemKind.Resume:
                    return SettingsMenuItem.Resume(id, labelKey);
                case SettingsMenuItemKind.Bindings:
                    return SettingsMenuItem.Bindings(id, labelKey);
                case SettingsMenuItemKind.Reset:
                    return SettingsMenuItem.Reset(id, labelKey);
                case SettingsMenuItemKind.Back:
                    return SettingsMenuItem.Back(id, labelKey);
                default:
                    return SettingsMenuItem.Command(id, labelKey, fields.ReadBool(IrreversibleItem, false));
            }
        }

        private static T Target<T>(ServerDataJson.Fields fields)
            where T : struct, System.Enum
        {
            return fields.ToEnum<T>(fields.ItemPath(TargetItem), fields.Require(TargetItem));
        }

        // 効かない項目を黙って読み飛ばすと、書いた人は効いていると思い込むので断る。
        private static void NoStep(ServerDataJson.Fields fields, SettingsMenuItemKind kind)
        {
            if (fields.Has(StepItem))
            {
                throw fields.Rejected(fields.ItemPath(StepItem), "a " + kind + " item has no value to step; leave the item out");
            }
        }

        private static void NoTarget(ServerDataJson.Fields fields, SettingsMenuItemKind kind)
        {
            if (fields.Has(TargetItem))
            {
                throw fields.Rejected(fields.ItemPath(TargetItem), "a " + kind + " item has no target; leave the item out");
            }
        }
    }
}
