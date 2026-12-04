using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 状態を文字列のキーで持つのは、開いた・拾った・倒したなどの意味をゲームが決め、台帳は形を知らずに済ませるため。
    public sealed class WorldStateLedger
    {
        public const int CurrentVersion = 1;

        public const int OldestReadableVersion = 1;

        // FileSaveStorage.ValidateSlot が通す名前 (区切り文字も '..' も無い) にしておく。
        public const string DefaultSlot = "world-state";

        internal const string VersionKey = "version";
        internal const string EntriesKey = "entries";
        internal const string SceneKey = "scene";
        internal const string ObjectKey = "id";
        internal const string StateKey = "state";

        private static readonly string[] _rootKeys = { VersionKey, EntriesKey };
        private static readonly string[] _entryKeys = { SceneKey, ObjectKey, StateKey };

        // 並びを固定するのは、同じ状態から同じ JSON を書き、クラウド同期で差分が出ないようにするため。
        private readonly SortedDictionary<string, SortedDictionary<string, string>> _scenes =
            new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);

        public int Count
        {
            get
            {
                var count = 0;
                foreach (var scene in _scenes.Values)
                {
                    count += scene.Count;
                }

                return count;
            }
        }

        public IReadOnlyList<WorldStateEntry> Entries
        {
            get
            {
                var entries = new List<WorldStateEntry>();
                foreach (var scene in _scenes)
                {
                    AddEntries(entries, scene.Key, scene.Value);
                }

                return entries;
            }
        }

        public IReadOnlyList<WorldStateEntry> InScene(string sceneId)
        {
            RequireId(sceneId, nameof(sceneId));
            var entries = new List<WorldStateEntry>();
            if (_scenes.TryGetValue(sceneId, out var objects))
            {
                AddEntries(entries, sceneId, objects);
            }

            return entries;
        }

        public bool TryGet(string sceneId, string objectId, out string state)
        {
            RequireId(sceneId, nameof(sceneId));
            RequireId(objectId, nameof(objectId));
            state = null;
            return _scenes.TryGetValue(sceneId, out var objects) && objects.TryGetValue(objectId, out state);
        }

        public void Set(string sceneId, string objectId, string state)
        {
            RequireId(sceneId, nameof(sceneId));
            RequireId(objectId, nameof(objectId));
            RequireState(state, nameof(state));
            if (!_scenes.TryGetValue(sceneId, out var objects))
            {
                objects = new SortedDictionary<string, string>(StringComparer.Ordinal);
                _scenes.Add(sceneId, objects);
            }

            objects[objectId] = state;
        }

        public bool Remove(string sceneId, string objectId)
        {
            RequireId(sceneId, nameof(sceneId));
            RequireId(objectId, nameof(objectId));
            if (!_scenes.TryGetValue(sceneId, out var objects) || !objects.Remove(objectId))
            {
                return false;
            }

            // 空のシーンを残さないのは、書き出す JSON を記録のある配置物だけにするため。
            if (objects.Count == 0)
            {
                _scenes.Remove(sceneId);
            }

            return true;
        }

        public int ClearScene(string sceneId)
        {
            RequireId(sceneId, nameof(sceneId));
            if (!_scenes.TryGetValue(sceneId, out var objects))
            {
                return 0;
            }

            _scenes.Remove(sceneId);
            return objects.Count;
        }

        // 新しい台帳に差し替えず中身を消すのは、配置物が握っている台帳への参照をそのまま使えるようにするため。
        public void Clear()
        {
            _scenes.Clear();
        }

        // セーブの他の項目と同じく、空白の無い 1 行で書く。
        public string ToJson()
        {
            var builder = new StringBuilder();
            var writer = new CampaignSaveWriter(builder);
            writer.Int(VersionKey, CurrentVersion);
            writer.BeginArray(EntriesKey);
            foreach (var scene in _scenes)
            {
                foreach (var entry in scene.Value)
                {
                    writer.BeginObject();
                    writer.String(SceneKey, scene.Key);
                    writer.String(ObjectKey, entry.Key);
                    writer.String(StateKey, entry.Value);
                    writer.EndObject();
                }
            }

            writer.EndArray();
            writer.Finish();
            return builder.ToString();
        }

        public static WorldStateLedger FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid save data: the root must be an object");
            }

            // 形式が変わっても判別できるよう、版は他の項目より先に確かめる。
            var version = CampaignSaveFields.ReadInt(root, VersionKey);
            if (version < OldestReadableVersion || version > CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported world state version {version.ToString(CultureInfo.InvariantCulture)} "
                    + $"(expected {OldestReadableVersion.ToString(CultureInfo.InvariantCulture)} to {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            CampaignSaveFields.RejectUnknownKeys(root, _rootKeys);
            var ledger = new WorldStateLedger();
            foreach (var entry in CampaignSaveFields.ReadObjects(root, EntriesKey))
            {
                CampaignSaveFields.RejectUnknownKeys(entry, _entryKeys);
                var sceneId = CampaignSaveFields.ReadString(entry, SceneKey);
                var objectId = CampaignSaveFields.ReadString(entry, ObjectKey);
                var state = CampaignSaveFields.ReadString(entry, StateKey);
                if (!IsValidId(sceneId) || !IsValidId(objectId))
                {
                    throw new FormatException("invalid save data: a world state entry has an empty scene or id");
                }

                if (state.Length == 0)
                {
                    throw new FormatException($"invalid save data: the world state of '{sceneId}/{objectId}' is empty");
                }

                // 同じ配置物が 2 度あると、どちらが正しいか分からないので、後勝ちにせず壊れたデータとして扱う。
                if (ledger.TryGet(sceneId, objectId, out _))
                {
                    throw new FormatException($"invalid save data: '{sceneId}/{objectId}' is recorded twice");
                }

                ledger.Set(sceneId, objectId, state);
            }

            return ledger;
        }

        public static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id);
        }

        internal static void RequireId(string id, string name)
        {
            if (id == null)
            {
                throw new ArgumentNullException(name);
            }

            if (!IsValidId(id))
            {
                throw new ArgumentException($"{name} must not be empty", name);
            }
        }

        internal static void RequireState(string state, string name)
        {
            if (state == null)
            {
                throw new ArgumentNullException(name);
            }

            if (state.Length == 0)
            {
                throw new ArgumentException($"{name} must not be empty; remove the entry instead", name);
            }
        }

        private static void AddEntries(List<WorldStateEntry> entries, string sceneId, SortedDictionary<string, string> objects)
        {
            foreach (var entry in objects)
            {
                entries.Add(new WorldStateEntry(sceneId, entry.Key, entry.Value));
            }
        }
    }
}
