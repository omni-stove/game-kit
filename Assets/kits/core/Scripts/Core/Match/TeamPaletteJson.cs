using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace GameKit.Core
{
    public static class TeamPaletteJson
    {
        public const string ResourcePath = "Tuning/palettes";

        public const string StandardItem = "standard";

        public const string RedGreenItem = "redGreen";

        public const string BlueYellowItem = "blueYellow";

        public const string FriendlyItem = "friendly";

        public const string EnemyItem = "enemy";

        public const string NeutralItem = "neutral";

        public const string HighlightItem = "highlight";

        public const string ObjectiveItem = "objective";

        public const string DangerItem = "danger";

        public const string ContestedItem = "contested";

        public const string SafeItem = "safe";

        public const string UsesMarksItem = "usesMarks";

        public const string FriendlyMarkItem = "friendlyMark";

        public const string EnemyMarkItem = "enemyMark";

        public const string SidesItem = "sides";

        public const string ColorVisionItem = "colorVision";

        // 保存 (ControlSettingsJson) と同じ名前にし、設定ファイルと palettes.json で同じモードを同じ語で書けるようにする。
        public const string ProtanItem = ControlSettingsJson.ProtanName;

        public const string DeutanItem = ControlSettingsJson.DeutanName;

        public const string TritanItem = ControlSettingsJson.TritanName;

        private const string _kind = "palettes JSON";

        private const string _colorForms = "\"#RRGGBB\" or an array of 3 numbers (r, g, b) from 0 to 1";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            StandardItem,
            RedGreenItem,
            BlueYellowItem,
        };

        public static IReadOnlyList<string> PaletteItemNames { get; } = new[]
        {
            FriendlyItem,
            EnemyItem,
            NeutralItem,
            HighlightItem,
            ObjectiveItem,
            DangerItem,
            ContestedItem,
            SafeItem,
            UsesMarksItem,
            FriendlyMarkItem,
            EnemyMarkItem,
            SidesItem,
            ColorVisionItem,
        };

        // "none" を置かないのは、モードなしの色は組の通常の色そのものだから。
        public static IReadOnlyList<string> ColorVisionItemNames { get; } = new[]
        {
            ProtanItem,
            DeutanItem,
            TritanItem,
        };

        // モードの色の中にさらにモードを書けないよう、ColorVisionItem を除いた項目にする。
        public static IReadOnlyList<string> VisionPaletteItemNames { get; } = new[]
        {
            FriendlyItem,
            EnemyItem,
            NeutralItem,
            HighlightItem,
            ObjectiveItem,
            DangerItem,
            ContestedItem,
            SafeItem,
            UsesMarksItem,
            FriendlyMarkItem,
            EnemyMarkItem,
            SidesItem,
        };

        private static readonly ColorVisionMode[] _visionModes =
        {
            ColorVisionMode.Protan,
            ColorVisionMode.Deutan,
            ColorVisionMode.Tritan,
        };

        public static IReadOnlyList<TeamPalette> Parse(string text, string sourceName)
        {
            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var fields = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                return new ReadOnlyCollection<TeamPalette>(new[]
                {
                    ReadPalette(fields, StandardItem, TeamPalette.Standard),
                    ReadPalette(fields, RedGreenItem, TeamPalette.RedGreen),
                    ReadPalette(fields, BlueYellowItem, TeamPalette.BlueYellow),
                });
            }
            catch (ServerDataJsonException e)
            {
                // KitTuning は TuningJsonException だけを「読めないので既定値で続ける」と扱う。
                var inner = e.InnerException is ArgumentException rejected ? (Exception)rejected : e;
                throw new TuningJsonException(e.SourceName, e.Item, e.Message, inner);
            }
        }

        private static TeamPalette ReadPalette(ServerDataJson.Fields root, string name, TeamPalette fallback)
        {
            var fields = root.Object(name, PaletteItemNames);
            if (fields == null)
            {
                return fallback;
            }

            var palette = ReadColors(fields, fallback);
            var visions = fields.Object(ColorVisionItem, ColorVisionItemNames);
            if (visions == null)
            {
                return palette;
            }

            // モードの色で書かなかった項目は、既定の組ではなく、この組の通常の色 (書き換えた後の色) を使う。
            var colors = palette;
            foreach (var mode in _visionModes)
            {
                var vision = visions.Object(ControlSettingsJson.ColorVisionModeName(mode), VisionPaletteItemNames);
                if (vision != null)
                {
                    palette = palette.WithVision(mode, ReadColors(vision, colors));
                }
            }

            return palette;
        }

        private static TeamPalette ReadColors(ServerDataJson.Fields fields, TeamPalette fallback)
        {
            var friendly = ReadColor(fields, FriendlyItem, fallback.Friendly);
            var enemy = ReadColor(fields, EnemyItem, fallback.Enemy);
            if (friendly == enemy)
            {
                throw fields.Rejected(
                    fields.ItemPath(EnemyItem), $"{enemy} is the same as '{fields.ItemPath(FriendlyItem)}', so the two teams cannot be told apart");
            }

            var friendlyMark = ReadMark(fields, FriendlyMarkItem, fallback.FriendlyMark);
            var enemyMark = ReadMark(fields, EnemyMarkItem, fallback.EnemyMark);
            if (friendlyMark == enemyMark)
            {
                throw fields.Rejected(
                    fields.ItemPath(EnemyMarkItem),
                    $"\"{enemyMark}\" is the same as '{fields.ItemPath(FriendlyMarkItem)}', so the two teams cannot be told apart by their marks");
            }

            return new TeamPalette(
                fallback.Kind,
                friendly,
                enemy,
                ReadColor(fields, NeutralItem, fallback.Neutral),
                ReadColor(fields, HighlightItem, fallback.Highlight),
                ReadColor(fields, ObjectiveItem, fallback.Objective),
                ReadColor(fields, DangerItem, fallback.Danger),
                ReadColor(fields, ContestedItem, fallback.Contested),
                ReadColor(fields, SafeItem, fallback.Safe),
                fields.ReadBool(UsesMarksItem, fallback.UsesMarks),
                ReadSides(fields, fallback.Sides),
                friendlyMark,
                enemyMark);
        }

        private static string ReadMark(ServerDataJson.Fields fields, string name, string fallback)
        {
            var node = fields.Find(name);
            if (node == null)
            {
                return fallback;
            }

            var item = fields.ItemPath(name);
            if (node.Kind != JsonNodeKind.String)
            {
                throw fields.Invalid(item, node, $"must be a string, but is {node.Describe()}");
            }

            if (node.Text.Length == 0)
            {
                throw fields.Invalid(item, node, $"must not be empty; set '{fields.ItemPath(UsesMarksItem)}' to false to show no marks");
            }

            return node.Text;
        }

        private static IReadOnlyList<PaletteColor> ReadSides(ServerDataJson.Fields fields, IReadOnlyList<PaletteColor> fallback)
        {
            var node = fields.Find(SidesItem);
            if (node == null)
            {
                return fallback;
            }

            var item = fields.ItemPath(SidesItem);
            if (node.Kind != JsonNodeKind.Array)
            {
                throw fields.Invalid(item, node, $"must be an array of colors ({_colorForms}), but is {node.Describe()}");
            }

            if (node.Elements.Count == 0)
            {
                throw fields.Invalid(item, node, "must have at least one color");
            }

            var sides = new PaletteColor[node.Elements.Count];
            for (var i = 0; i < sides.Length; i++)
            {
                sides[i] = ToColor(fields, item + "[" + i.ToString(CultureInfo.InvariantCulture) + "]", node.Elements[i]);
            }

            return sides;
        }

        private static PaletteColor ReadColor(ServerDataJson.Fields fields, string name, PaletteColor fallback)
        {
            var node = fields.Find(name);
            return node == null ? fallback : ToColor(fields, fields.ItemPath(name), node);
        }

        private static PaletteColor ToColor(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            switch (node.Kind)
            {
                case JsonNodeKind.String:
                    return FromHex(fields, item, node);
                case JsonNodeKind.Array:
                    return FromComponents(fields, item, node);
                default:
                    throw fields.Invalid(item, node, $"must be {_colorForms}, but is {node.Describe()}");
            }
        }

        // FromBytes を通すのは、既定の組の FromBytes で決めた色と同じ値に読めるようにするため。
        private static PaletteColor FromHex(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            var text = node.Text;
            if (text.Length != 7 || text[0] != '#')
            {
                throw fields.Invalid(item, node, $"must be {_colorForms}, but is \"{text}\"");
            }

            for (var i = 1; i < text.Length; i++)
            {
                if (!IsHexDigit(text[i]))
                {
                    throw fields.Invalid(item, node, $"must be {_colorForms}, but \"{text}\" has a character that is not a hex digit");
                }
            }

            return PaletteColor.FromBytes(HexByte(text, 1), HexByte(text, 3), HexByte(text, 5));
        }

        private static PaletteColor FromComponents(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            if (node.Elements.Count != 3)
            {
                throw fields.Invalid(
                    item, node, $"must have 3 numbers (r, g, b), but has {node.Elements.Count.ToString(CultureInfo.InvariantCulture)}");
            }

            return new PaletteColor(
                Component(fields, item, node, 0),
                Component(fields, item, node, 1),
                Component(fields, item, node, 2));
        }

        private static float Component(ServerDataJson.Fields fields, string item, JsonNode array, int index)
        {
            var element = array.Elements[index];
            var path = item + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
            var value = fields.ToFloat(path, element);
            if (!(value >= 0f && value <= 1f))
            {
                throw fields.Invalid(path, element, $"must be from 0 to 1, but is {element.Text}");
            }

            return value;
        }

        private static bool IsHexDigit(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
        }

        private static byte HexByte(string text, int start)
        {
            return byte.Parse(text.AsSpan(start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        }
    }
}
