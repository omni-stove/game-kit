using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    // 項目名は AimAlternateSpec のコンストラクター引数と同じにし、投げた不正をそのまま項目に結び付ける。
    internal static class AimAlternateSpecJson
    {
        public const string AlternateItem = "alternate";
        public const string ModeItem = "mode";
        public const string ZoomItem = "zoom";
        public const string MoveSpeedMultiplierItem = "moveSpeedMultiplier";
        public const string RecoilMultiplierItem = "recoilMultiplier";
        public const string PreSpinItem = "preSpin";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            ModeItem, ZoomItem, MoveSpeedMultiplierItem, RecoilMultiplierItem, PreSpinItem,
        };

        public static AimAlternateSpec Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            try
            {
                return new AimAlternateSpec(
                    fields.ReadEnum(ModeItem, AimAlternateSpec.DefaultMode),
                    fields.ReadBool(ZoomItem, AimAlternateSpec.DefaultZoom),
                    fields.ReadFloat(MoveSpeedMultiplierItem, AimAlternateSpec.DefaultMoveSpeedMultiplier),
                    fields.ReadFloat(RecoilMultiplierItem, AimAlternateSpec.DefaultRecoilMultiplier),
                    fields.ReadBool(PreSpinItem, AimAlternateSpec.DefaultPreSpin));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        public static void Write(JsonWriter writer, AimAlternateSpec alternate)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            // 既定のままの武器の JSON を、この項目を足す前と同じ文字列のまま書き戻す。
            if (alternate == null || alternate.IsDefault)
            {
                return;
            }

            writer.BeginObject(AlternateItem);
            writer.Enum(ModeItem, alternate.Mode);
            writer.Bool(ZoomItem, alternate.Zoom);
            writer.Float(MoveSpeedMultiplierItem, alternate.MoveSpeedMultiplier);
            writer.Float(RecoilMultiplierItem, alternate.RecoilMultiplier);
            writer.Bool(PreSpinItem, alternate.PreSpin);
            writer.EndObject();
        }

        private static bool Known(string item)
        {
            foreach (var name in ItemNames)
            {
                if (string.Equals(name, item, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
