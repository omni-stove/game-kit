using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public static class MinimalSpecJson
    {
        public const string PlayerRadiusItem = "playerRadius";
        public const string PlayerHeightItem = "playerHeight";
        public const string MoveSpeedItem = "moveSpeed";
        public const string JumpSpeedItem = "jumpSpeed";
        public const string GravityItem = "gravity";
        public const string PlayerMaxHealthItem = "playerMaxHealth";
        public const string PlayerSpawnItem = "playerSpawn";
        public const string SlopeLimitDegreesItem = "slopeLimitDegrees";
        public const string StepOffsetItem = "stepOffset";
        public const string SkinWidthItem = "skinWidth";
        public const string AttackRangeItem = "attackRange";
        public const string AttackDamageItem = "attackDamage";
        public const string AttackCooldownSecondsItem = "attackCooldownSeconds";
        public const string KillHeightItem = "killHeight";
        public const string FallDamageItem = "fallDamage";
        public const string FloorHalfExtentsItem = "floorHalfExtents";
        public const string TargetMaxHealthItem = "targetMaxHealth";
        public const string TargetHalfExtentsItem = "targetHalfExtents";
        public const string TargetPositionsItem = "targetPositions";
        public const string TimeLimitSecondsItem = "timeLimitSeconds";
        public const string TargetsToWinItem = "targetsToWin";
        public const string TrophyItemIdItem = "trophyItemId";
        public const string TrophyNameKeyItem = "trophyNameKey";
        public const string TrophyMaxStackItem = "trophyMaxStack";
        public const string CameraOffsetItem = "cameraOffset";
        public const string AttackMaxChargesItem = "attackMaxCharges";
        public const string AttackChargeSecondsItem = "attackChargeSeconds";
        public const string PlayerFactionIdItem = "playerFactionId";
        public const string TargetFactionIdsItem = "targetFactionIds";
        public const string PlayerModifiersItem = "playerModifiers";
        public const string HitStopStrengthIdItem = "hitStopStrengthId";
        public const string BreakHitStopStrengthIdItem = "breakHitStopStrengthId";
        public const string RestartSceneIdItem = "restartSceneId";
        public const string TargetCodexIdsItem = "targetCodexIds";
        public const string HitCameraPunchItem = "hitCameraPunch";
        public const string HitScreenPulseIdItem = "hitScreenPulseId";
        public const string NoticeSecondsItem = "noticeSeconds";

        public const string StatIdItem = "statId";
        public const string SourceIdItem = "sourceId";
        public const string KindItem = "kind";
        public const string ValueItem = "value";
        public const string DurationSecondsItem = "durationSeconds";

        private const string _kind = "minimal sample JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            PlayerRadiusItem,
            PlayerHeightItem,
            MoveSpeedItem,
            JumpSpeedItem,
            GravityItem,
            PlayerMaxHealthItem,
            PlayerSpawnItem,
            SlopeLimitDegreesItem,
            StepOffsetItem,
            SkinWidthItem,
            AttackRangeItem,
            AttackDamageItem,
            AttackCooldownSecondsItem,
            KillHeightItem,
            FallDamageItem,
            FloorHalfExtentsItem,
            TargetMaxHealthItem,
            TargetHalfExtentsItem,
            TargetPositionsItem,
            TimeLimitSecondsItem,
            TargetsToWinItem,
            TrophyItemIdItem,
            TrophyNameKeyItem,
            TrophyMaxStackItem,
            CameraOffsetItem,
            AttackMaxChargesItem,
            AttackChargeSecondsItem,
            PlayerFactionIdItem,
            TargetFactionIdsItem,
            PlayerModifiersItem,
            HitStopStrengthIdItem,
            BreakHitStopStrengthIdItem,
            RestartSceneIdItem,
            TargetCodexIdsItem,
            HitCameraPunchItem,
            HitScreenPulseIdItem,
            NoticeSecondsItem,
        };

        // 項目名は StatModifier の引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ModifierItemNames { get; } = new[]
        {
            StatIdItem,
            SourceIdItem,
            KindItem,
            ValueItem,
            DurationSecondsItem,
        };

        public static MinimalSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => Build(fields));
        }

        private static MinimalSpec Build(ServerDataJson.Fields fields)
        {
            // 補正の一覧は要素ごとに項目のパスを付けて断るので、Spec を作る前に読む。
            var modifiers = SpecJsonReader.ReadList(fields, PlayerModifiersItem, ModifierItemNames, ReadModifier);
            var factionIds = SpecJsonReader.ReadStrings(fields, TargetFactionIdsItem);
            var codexIds = SpecJsonReader.ReadStrings(fields, TargetCodexIdsItem);
            return SpecJsonReader.Build(fields, ItemNames, () => new MinimalSpec(
                fields.ReadFloat(PlayerRadiusItem, MinimalSpec.DefaultPlayerRadius),
                fields.ReadFloat(PlayerHeightItem, MinimalSpec.DefaultPlayerHeight),
                fields.ReadFloat(MoveSpeedItem, MinimalSpec.DefaultMoveSpeed),
                fields.ReadFloat(JumpSpeedItem, MinimalSpec.DefaultJumpSpeed),
                fields.ReadFloat(GravityItem, MinimalSpec.DefaultGravity),
                fields.ReadInt(PlayerMaxHealthItem, MinimalSpec.DefaultPlayerMaxHealth),
                OptionalVector(fields, PlayerSpawnItem),
                fields.ReadFloat(SlopeLimitDegreesItem, GameKit.World.CapsuleMoverSpec.DefaultSlopeLimitDegrees),
                fields.ReadFloat(StepOffsetItem, GameKit.World.CapsuleMoverSpec.DefaultStepOffset),
                fields.ReadFloat(SkinWidthItem, GameKit.World.CapsuleMoverSpec.DefaultSkinWidth),
                fields.ReadFloat(AttackRangeItem, MinimalSpec.DefaultAttackRange),
                fields.ReadInt(AttackDamageItem, MinimalSpec.DefaultAttackDamage),
                fields.ReadFloat(AttackCooldownSecondsItem, MinimalSpec.DefaultAttackCooldownSeconds),
                fields.ReadFloat(KillHeightItem, MinimalSpec.DefaultKillHeight),
                fields.ReadInt(FallDamageItem, MinimalSpec.DefaultFallDamage),
                OptionalVector(fields, FloorHalfExtentsItem),
                fields.ReadInt(TargetMaxHealthItem, MinimalSpec.DefaultTargetMaxHealth),
                OptionalVector(fields, TargetHalfExtentsItem),
                ReadPositions(fields),
                fields.ReadFloat(TimeLimitSecondsItem, MinimalSpec.DefaultTimeLimitSeconds),
                fields.ReadInt(TargetsToWinItem, MinimalSpec.DefaultTargetsToWin),
                fields.ReadString(TrophyItemIdItem, MinimalSpec.DefaultTrophyItemId),
                fields.ReadString(TrophyNameKeyItem, MinimalSpec.DefaultTrophyNameKey),
                fields.ReadInt(TrophyMaxStackItem, MinimalSpec.DefaultTrophyMaxStack),
                OptionalVector(fields, CameraOffsetItem),
                fields.ReadInt(AttackMaxChargesItem, MinimalSpec.DefaultAttackMaxCharges),
                fields.ReadFloat(AttackChargeSecondsItem, MinimalSpec.DefaultAttackChargeSeconds),
                fields.ReadString(PlayerFactionIdItem, MinimalSpec.DefaultPlayerFactionId),
                factionIds,
                modifiers,
                fields.ReadString(HitStopStrengthIdItem, MinimalSpec.DefaultHitStopStrengthId),
                fields.ReadString(BreakHitStopStrengthIdItem, MinimalSpec.DefaultBreakHitStopStrengthId),
                fields.ReadString(RestartSceneIdItem, MinimalSpec.DefaultRestartSceneId),
                codexIds,
                fields.ReadFloat(HitCameraPunchItem, MinimalSpec.DefaultHitCameraPunch),
                fields.ReadString(HitScreenPulseIdItem, MinimalSpec.DefaultHitScreenPulseId),
                fields.ReadFloat(NoticeSecondsItem, MinimalSpec.DefaultNoticeSeconds)));
        }

        // 種類と値は補正ごとに意味が違うので既定を混ぜず書かせ、時間だけは書かなければ外れない補正と読む。
        private static StatModifier ReadModifier(ServerDataJson.Fields entry)
        {
            var statId = SpecJsonReader.RequireText(entry, StatIdItem);
            var sourceId = SpecJsonReader.RequireText(entry, SourceIdItem);
            var kind = entry.ToEnum<StatModifierKind>(entry.ItemPath(KindItem), entry.Require(KindItem));
            var value = entry.ToFloat(entry.ItemPath(ValueItem), entry.Require(ValueItem));
            var durationSeconds = entry.ReadFloat(DurationSecondsItem, StatModifier.Permanent);
            return new StatModifier(statId, sourceId, kind, value, durationSeconds);
        }

        private static Vector3? OptionalVector(ServerDataJson.Fields fields, string name)
        {
            return fields.Find(name) == null ? (Vector3?)null : fields.ReadVector3(name);
        }

        private static List<Vector3> ReadPositions(ServerDataJson.Fields fields)
        {
            if (fields.Find(TargetPositionsItem) == null)
            {
                return null;
            }

            var nodes = fields.Array(TargetPositionsItem);
            var positions = new List<Vector3>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                var item = fields.ElementPath(TargetPositionsItem, i);
                var node = nodes[i];
                if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 3)
                {
                    throw fields.Invalid(item, node, "must be an array of 3 numbers (x, y, z)");
                }

                positions.Add(new Vector3(
                    fields.ToFloat(item + "[0]", node.Elements[0]),
                    fields.ToFloat(item + "[1]", node.Elements[1]),
                    fields.ToFloat(item + "[2]", node.Elements[2])));
            }

            return positions;
        }

        public static string Write(MinimalSpec spec)
        {
            if (spec == null)
            {
                throw new System.ArgumentNullException(nameof(spec));
            }

            var writer = new JsonWriter();
            writer.Float(PlayerRadiusItem, spec.PlayerRadius);
            writer.Float(PlayerHeightItem, spec.PlayerHeight);
            writer.Float(MoveSpeedItem, spec.MoveSpeed);
            writer.Float(JumpSpeedItem, spec.JumpSpeed);
            writer.Float(GravityItem, spec.Gravity);
            writer.Int(PlayerMaxHealthItem, spec.PlayerMaxHealth);
            writer.Vector3(PlayerSpawnItem, spec.PlayerSpawn);
            writer.Float(SlopeLimitDegreesItem, spec.Mover.SlopeLimitDegrees);
            writer.Float(StepOffsetItem, spec.Mover.StepOffset);
            writer.Float(SkinWidthItem, spec.Mover.SkinWidth);
            writer.Float(AttackRangeItem, spec.AttackRange);
            writer.Int(AttackDamageItem, spec.AttackDamage);
            writer.Float(AttackCooldownSecondsItem, spec.AttackCooldownSeconds);
            writer.Float(KillHeightItem, spec.KillHeight);
            writer.Int(FallDamageItem, spec.FallDamage);
            writer.Vector3(FloorHalfExtentsItem, spec.FloorHalfExtents);
            writer.Int(TargetMaxHealthItem, spec.TargetMaxHealth);
            writer.Vector3(TargetHalfExtentsItem, spec.TargetHalfExtents);
            writer.BeginArray(TargetPositionsItem);
            foreach (var position in spec.TargetPositions)
            {
                writer.Element(
                    "[" + JsonWriter.FloatText(position.X) + ", " + JsonWriter.FloatText(position.Y) + ", " + JsonWriter.FloatText(position.Z) + "]");
            }

            writer.EndArray();
            writer.Float(TimeLimitSecondsItem, spec.TimeLimitSeconds);
            writer.Int(TargetsToWinItem, spec.TargetsToWin);
            writer.String(TrophyItemIdItem, spec.TrophyItemId);
            writer.String(TrophyNameKeyItem, spec.TrophyNameKey);
            writer.Int(TrophyMaxStackItem, spec.TrophyMaxStack);
            writer.Vector3(CameraOffsetItem, spec.CameraOffset);
            writer.Int(AttackMaxChargesItem, spec.AttackMaxCharges);
            writer.Float(AttackChargeSecondsItem, spec.AttackChargeSeconds);
            writer.String(PlayerFactionIdItem, spec.PlayerFactionId);
            writer.StringArray(TargetFactionIdsItem, spec.TargetFactionIds);
            writer.BeginArray(PlayerModifiersItem);
            foreach (var modifier in spec.PlayerModifiers)
            {
                writer.BeginElement();
                writer.String(StatIdItem, modifier.StatId);
                writer.String(SourceIdItem, modifier.SourceId);
                writer.Enum(KindItem, modifier.Kind);
                writer.Float(ValueItem, modifier.Value);

                // JSON に無限大は書けないので、外れない補正は時間を書かずに表す。
                if (modifier.Expires)
                {
                    writer.Float(DurationSecondsItem, modifier.DurationSeconds);
                }

                writer.EndObject();
            }

            writer.EndArray();
            writer.String(HitStopStrengthIdItem, spec.HitStopStrengthId);
            writer.String(BreakHitStopStrengthIdItem, spec.BreakHitStopStrengthId);
            writer.String(RestartSceneIdItem, spec.RestartSceneId);
            writer.StringArray(TargetCodexIdsItem, spec.TargetCodexIds);
            writer.Float(HitCameraPunchItem, spec.HitCameraPunch);
            writer.String(HitScreenPulseIdItem, spec.HitScreenPulseId);
            writer.Float(NoticeSecondsItem, spec.NoticeSeconds);
            return writer.Finish();
        }
    }
}
