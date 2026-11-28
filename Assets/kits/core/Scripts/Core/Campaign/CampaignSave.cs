using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 型引数の無い CampaignSave に置くのは、部品の型を書かずに版と読み込みを使えるようにするため。
    public static class CampaignSave
    {
        public const int CurrentVersion = 3;

        // 2 から core の項目は変わっていない。版で違うのは部品の項目なので、部品の書式に版を渡して読ませる。
        public const int OldestReadableVersion = 2;

        internal const string VersionKey = "version";
        internal const string MissionIdKey = "missionId";
        internal const string CheckpointIdKey = "checkpointId";
        internal const string HealthKey = "health";
        internal const string ObjectivesKey = "objectives";
        internal const string ObjectiveIdKey = "id";
        internal const string ObjectiveStateKey = "state";
        internal const string ObjectiveCountKey = "count";

        private static readonly string[] _coreKeys = { VersionKey, MissionIdKey, CheckpointIdKey, HealthKey, ObjectivesKey };

        private static readonly string[] _objectiveKeys = { ObjectiveIdKey, ObjectiveStateKey, ObjectiveCountKey };

        public static IReadOnlyList<string> CoreKeys => _coreKeys;

        public static CampaignSave<TPart> FromJson<TPart>(string json, ICampaignSavePartFormat<TPart> format)
            where TPart : class, ICampaignSavePart
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            var known = KnownKeys(format);
            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid save data: the root must be an object");
            }

            // 形式が変わっても判別できるよう、バージョンは他の項目より先に確かめる。
            var version = CampaignSaveFields.ReadInt(root, VersionKey);
            if (version < OldestReadableVersion || version > CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported save data version {version.ToString(CultureInfo.InvariantCulture)} "
                    + $"(expected {OldestReadableVersion.ToString(CultureInfo.InvariantCulture)} to {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            CampaignSaveFields.RejectUnknownKeys(root, known);
            var missionId = CampaignSaveFields.ReadString(root, MissionIdKey);
            var checkpointId = CampaignSaveFields.ReadString(root, CheckpointIdKey);
            var health = CampaignSaveFields.ReadInt(root, HealthKey);
            var entries = CampaignSaveFields.ReadObjects(root, ObjectivesKey);

            try
            {
                var part = format.Read(root, version)
                    ?? throw new InvalidOperationException("the save part format returned no part");

                var objectives = new List<ObjectiveProgress>(entries.Count);
                foreach (var entry in entries)
                {
                    CampaignSaveFields.RejectUnknownKeys(entry, _objectiveKeys);
                    objectives.Add(new ObjectiveProgress(
                        CampaignSaveFields.ReadString(entry, ObjectiveIdKey),
                        ParseState(CampaignSaveFields.ReadString(entry, ObjectiveStateKey)),
                        CampaignSaveFields.ReadInt(entry, ObjectiveCountKey)));
                }

                return new CampaignSave<TPart>(missionId, checkpointId, health, objectives, part);
            }
            catch (ArgumentException e)
            {
                // 値が範囲外などで組み立てられないのも、壊れたデータとして扱う。
                throw new FormatException("invalid save data: " + e.Message, e);
            }
        }

        // enum の名前を変えてもセーブデータの形式が変わらないよう、名前をここで固定する。
        internal static string StateName(ObjectiveState state)
        {
            switch (state)
            {
                case ObjectiveState.Locked:
                    return "locked";
                case ObjectiveState.Active:
                    return "active";
                case ObjectiveState.Completed:
                    return "completed";
                case ObjectiveState.Failed:
                    return "failed";
                default:
                    throw new ArgumentOutOfRangeException(nameof(state), state, "unknown objective state");
            }
        }

        private static ObjectiveState ParseState(string name)
        {
            switch (name)
            {
                case "locked":
                    return ObjectiveState.Locked;
                case "active":
                    return ObjectiveState.Active;
                case "completed":
                    return ObjectiveState.Completed;
                case "failed":
                    return ObjectiveState.Failed;
                default:
                    throw new FormatException($"invalid save data: unknown objective state '{name}'");
            }
        }

        // 部品の書式の誤りは壊れたセーブではなく組み立ての誤りなので、FormatException にせず読む前に断る。
        private static HashSet<string> KnownKeys<TPart>(ICampaignSavePartFormat<TPart> format)
            where TPart : class, ICampaignSavePart
        {
            if (format == null)
            {
                throw new ArgumentNullException(nameof(format));
            }

            if (format.Keys == null)
            {
                throw new ArgumentException("the save part format must list its keys", nameof(format));
            }

            var known = new HashSet<string>(_coreKeys, StringComparer.Ordinal);
            foreach (var key in format.Keys)
            {
                if (string.IsNullOrEmpty(key))
                {
                    throw new ArgumentException("the save part format lists an empty key", nameof(format));
                }

                if (!known.Add(key))
                {
                    throw new ArgumentException($"the save part format lists '{key}', which is already a key of the save", nameof(format));
                }
            }

            return known;
        }
    }

    public sealed class CampaignSave<TPart>
        where TPart : class, ICampaignSavePart
    {
        public CampaignSave(
            string missionId,
            string checkpointId,
            int health,
            IEnumerable<ObjectiveProgress> objectives,
            TPart part)
        {
            if (missionId == null)
            {
                throw new ArgumentNullException(nameof(missionId));
            }

            if (missionId.Length == 0)
            {
                throw new ArgumentException("missionId must not be empty", nameof(missionId));
            }

            if (health <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(health), health, "health must be positive");
            }

            if (objectives == null)
            {
                throw new ArgumentNullException(nameof(objectives));
            }

            var list = new List<ObjectiveProgress>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var objective in objectives)
            {
                if (objective == null)
                {
                    throw new ArgumentException("objectives must not contain null", nameof(objectives));
                }

                if (!ids.Add(objective.Id))
                {
                    throw new ArgumentException($"duplicate objective id '{objective.Id}'", nameof(objectives));
                }

                list.Add(objective);
            }

            Version = CampaignSave.CurrentVersion;
            MissionId = missionId;
            CheckpointId = checkpointId ?? string.Empty;
            Health = health;
            Objectives = new ReadOnlyCollection<ObjectiveProgress>(list);
            Part = part ?? throw new ArgumentNullException(nameof(part));
        }

        public int Version { get; }

        public string MissionId { get; }

        public string CheckpointId { get; }

        public int Health { get; }

        public IReadOnlyList<ObjectiveProgress> Objectives { get; }

        public TPart Part { get; }

        // 部品の項目は体力と目標の間に書く。前の版のセーブと同じ並びの JSON にするため。
        public string ToJson()
        {
            var builder = new StringBuilder();
            var writer = new CampaignSaveWriter(builder);
            writer.Int(CampaignSave.VersionKey, Version);
            writer.String(CampaignSave.MissionIdKey, MissionId);
            writer.String(CampaignSave.CheckpointIdKey, CheckpointId);
            writer.Int(CampaignSave.HealthKey, Health);
            Part.Write(writer);
            writer.BeginArray(CampaignSave.ObjectivesKey);
            foreach (var objective in Objectives)
            {
                writer.BeginObject();
                writer.String(CampaignSave.ObjectiveIdKey, objective.Id);
                writer.String(CampaignSave.ObjectiveStateKey, CampaignSave.StateName(objective.State));
                writer.Int(CampaignSave.ObjectiveCountKey, objective.Count);
                writer.EndObject();
            }

            writer.EndArray();
            writer.Finish();
            return builder.ToString();
        }
    }
}
