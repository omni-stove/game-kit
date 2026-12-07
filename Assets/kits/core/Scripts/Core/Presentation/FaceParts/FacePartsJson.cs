using System.Collections.Generic;

namespace GameKit.Core
{
    public static class FacePartsJson
    {
        public const string ResourcePath = "Tuning/face-parts";

        public const string CellHysteresisItem = "cellHysteresis";
        public const string PartsItem = "parts";

        public const string IdItem = "id";
        public const string MirrorItem = "mirror";
        public const string YawItem = "yaw";
        public const string PitchItem = "pitch";
        public const string CellsItem = "cells";

        public const string AngleItem = "angle";
        public const string XItem = "x";
        public const string YItem = "y";

        public const string FromItem = "from";
        public const string CellItem = "cell";

        private const string _kind = "face parts JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { CellHysteresisItem, PartsItem };

        public static IReadOnlyList<string> PartItemNames { get; } = new[] { IdItem, MirrorItem, YawItem, PitchItem, CellsItem };

        public static IReadOnlyList<string> KeyItemNames { get; } = new[] { AngleItem, XItem, YItem };

        public static IReadOnlyList<string> CellItemNames { get; } = new[] { FromItem, CellItem };

        public static FacePartsSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var hysteresis = fields.ReadFloat(CellHysteresisItem, FacePartsSpec.DefaultCellHysteresis);
                var parts = SpecJsonReader.ReadList(fields, PartsItem, PartItemNames, ReadPart);
                return SpecJsonReader.Build(fields, ItemNames, () => new FacePartsSpec(hysteresis, parts));
            });
        }

        // パーツの中で書かない一覧は「動かさない」と読む。既定のパーツのキーを別のパーツに混ぜないため。
        private static FacePartSpec ReadPart(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var mirror = entry.ReadBool(MirrorItem, false);
            var yaw = SpecJsonReader.ReadList(entry, YawItem, KeyItemNames, ReadKey);
            var pitch = SpecJsonReader.ReadList(entry, PitchItem, KeyItemNames, ReadKey);
            var cells = SpecJsonReader.ReadList(entry, CellsItem, CellItemNames, ReadCell);
            return new FacePartSpec(id, mirror, yaw, pitch, cells);
        }

        private static FaceCurveKey ReadKey(ServerDataJson.Fields entry)
        {
            var angle = entry.ToFloat(entry.ItemPath(AngleItem), entry.Require(AngleItem));
            return new FaceCurveKey(angle, entry.ReadFloat(XItem, 0f), entry.ReadFloat(YItem, 0f));
        }

        private static FacePartCell ReadCell(ServerDataJson.Fields entry)
        {
            var from = entry.ToFloat(entry.ItemPath(FromItem), entry.Require(FromItem));
            var cell = entry.ToInt(entry.ItemPath(CellItem), entry.Require(CellItem));
            return new FacePartCell(from, cell);
        }
    }
}
