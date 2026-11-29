using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    public sealed class PlayerProfile : IEquatable<PlayerProfile>
    {
        public const int CurrentVersion = 7;

        public const int OldestReadableVersion = 1;

        private const string _versionKey = "version";
        private const string _xpKey = "xp";
        private const string _killsKey = "kills";
        private const string _assistsKey = "assists";
        private const string _deathsKey = "deaths";
        private const string _matchesKey = "matches";
        private const string _winsKey = "wins";
        private const string _ratingKey = "rating";
        private const string _statsKey = "stats";
        private const string _playSecondsKey = "playSeconds";
        private const string _achievementsKey = "achievements";
        private const string _cosmeticsKey = "cosmetics";

        // 版 4 から 6 は頭と近接のキルを項目として持っていた。Core がジャンルの Id を知るのはこの読み替えのためだけで、
        // 読み替え先の Id を shooter の統計のキー (Shooter.Core.ShooterStats) と同じにして、古い保存の数をそのまま引き継ぐ。
        private const string _oldHeadshotsKey = "headshots";
        private const string _oldMeleeKillsKey = "meleeKills";
        private const string _oldHeadshotsStat = "headshots";
        private const string _oldMeleeKillsStat = "melee-kills";

        private static readonly string[] _version1Keys = { _versionKey, _xpKey, _killsKey, _deathsKey, _matchesKey, _winsKey };

        private static readonly string[] _version2Keys = { _versionKey, _xpKey, _killsKey, _assistsKey, _deathsKey, _matchesKey, _winsKey };

        private static readonly string[] _version3Keys = { _versionKey, _xpKey, _killsKey, _assistsKey, _deathsKey, _matchesKey, _winsKey, _ratingKey };

        private static readonly string[] _version4Keys =
        {
            _versionKey, _xpKey, _killsKey, _assistsKey, _deathsKey, _matchesKey, _winsKey, _ratingKey,
            _oldHeadshotsKey, _oldMeleeKillsKey, _playSecondsKey, _achievementsKey,
        };

        private static readonly string[] _version5Keys =
        {
            _versionKey, _xpKey, _killsKey, _assistsKey, _deathsKey, _matchesKey, _winsKey, _ratingKey,
            _oldHeadshotsKey, _oldMeleeKillsKey, _playSecondsKey, _achievementsKey, _cosmeticsKey,
        };

        private static readonly string[] _version6Keys =
        {
            _versionKey, _xpKey, _killsKey, _assistsKey, _deathsKey, _matchesKey, _winsKey,
            _oldHeadshotsKey, _oldMeleeKillsKey, _playSecondsKey, _achievementsKey, _cosmeticsKey,
        };

        private static readonly string[] _keys =
        {
            _versionKey, _xpKey, _killsKey, _assistsKey, _deathsKey, _matchesKey, _winsKey,
            _statsKey, _playSecondsKey, _achievementsKey, _cosmeticsKey,
        };

        private static readonly string[] _noAchievements = Array.Empty<string>();

        private static readonly CosmeticKind[] _cosmeticKinds = (CosmeticKind[])Enum.GetValues(typeof(CosmeticKind));

        private static readonly IReadOnlyDictionary<string, int> _noStats = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>());

        public static readonly PlayerProfile Empty = new PlayerProfile(0, 0, 0, 0, 0, 0);

        private readonly string[] _achievements;

        // 種類ごとに 1 つだけ着けるので、CosmeticKind の並びの順に Id (着けていなければ null) を持つ。
        private readonly string[] _cosmetics;

        // Id の順 (Ordinal) に並べて持つのは、保存の文字列と比べ方を、数えた順に依らず 1 つに決めるため。0 の数は持たない。
        private readonly string[] _statIds;
        private readonly int[] _statCounts;

        public PlayerProfile(int xp, int kills, int deaths, int matches, int wins)
            : this(xp, kills, deaths, matches, wins, 0)
        {
        }

        public PlayerProfile(int xp, int kills, int deaths, int matches, int wins, int assists)
            : this(xp, kills, deaths, matches, wins, assists, null, 0, null)
        {
        }

        // stats はプロフィールが項目として持つ数 (PlayerStat.Names) の外の、Id ごとの数。
        // 着けている Id がカタログにあるか・解けているかは確かめない。カタログはゲームが差し替えるので、読めない Id も消さずに残し、使う側が既定の見た目にする。
        public PlayerProfile(
            int xp,
            int kills,
            int deaths,
            int matches,
            int wins,
            int assists,
            IReadOnlyDictionary<string, int> stats,
            int playSeconds,
            IReadOnlyList<string> achievements,
            IReadOnlyDictionary<CosmeticKind, string> cosmetics = null)
        {
            RequireNonNegative(xp, nameof(xp));
            RequireNonNegative(kills, nameof(kills));
            RequireNonNegative(deaths, nameof(deaths));
            RequireNonNegative(matches, nameof(matches));
            RequireNonNegative(wins, nameof(wins));
            RequireNonNegative(assists, nameof(assists));
            RequireNonNegative(playSeconds, nameof(playSeconds));
            if (wins > matches)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(wins), wins, $"wins must not be more than matches ({matches.ToString(CultureInfo.InvariantCulture)})");
            }

            // Id ごとの数をキル以下に縛らないのは、キルと内訳を別の記録係が同じ知らせから数え、どちらが先に数えるかが購読の順で決まるため。
            Version = CurrentVersion;
            Xp = xp;
            Kills = kills;
            Deaths = deaths;
            Matches = matches;
            Wins = wins;
            Assists = assists;
            PlaySeconds = playSeconds;
            CopyStats(stats, out _statIds, out _statCounts);
            _achievements = CopyAchievements(achievements);
            _cosmetics = CopyCosmetics(cosmetics);
        }

        private PlayerProfile(PlayerProfile source, string[] statIds, int[] statCounts, int playSeconds, string[] achievements, string[] cosmetics)
        {
            Version = CurrentVersion;
            Xp = source.Xp;
            Kills = source.Kills;
            Deaths = source.Deaths;
            Matches = source.Matches;
            Wins = source.Wins;
            Assists = source.Assists;
            PlaySeconds = playSeconds;
            _statIds = statIds;
            _statCounts = statCounts;
            _achievements = achievements;
            _cosmetics = cosmetics;
        }

        public int Version { get; }

        public int Xp { get; }

        public int Kills { get; }

        public int Assists { get; }

        public int Deaths { get; }

        public int Matches { get; }

        public int Wins { get; }

        public int PlaySeconds { get; }

        // プロフィールが項目として持つ数の外の、Id ごとの数。Id の順に並び、0 の数は入らない。
        public IReadOnlyDictionary<string, int> Stats => StatMap(_statIds, _statCounts);

        // 解いた順に持つのは、統計の画面で新しく解いたものを後ろに並べるため。
        public IReadOnlyList<string> Achievements => _achievements;

        // 数えたことの無い Id は 0。
        public int CountOf(string stat)
        {
            var id = PlayerStat.Require(stat, nameof(stat));
            switch (id)
            {
                case PlayerStat.Kills:
                    return Kills;
                case PlayerStat.Deaths:
                    return Deaths;
                case PlayerStat.Assists:
                    return Assists;
                case PlayerStat.MatchesPlayed:
                    return Matches;
                case PlayerStat.MatchesWon:
                    return Wins;
                default:
                    var index = Array.BinarySearch(_statIds, id, StringComparer.Ordinal);
                    return index >= 0 ? _statCounts[index] : 0;
            }
        }

        public bool HasAchievement(string id)
        {
            return id != null && Array.IndexOf(_achievements, id) >= 0;
        }

        public IReadOnlyDictionary<CosmeticKind, string> Cosmetics => CosmeticMap(_cosmetics);

        // 着けていなければ null
        public string EquippedCosmetic(CosmeticKind kind)
        {
            return _cosmetics[CosmeticIndex(kind)];
        }

        // ProgressionLedger が数える項目だけを差し替え、実績の記録係が数える項目は持ち越す。
        public PlayerProfile WithRecord(int xp, int kills, int deaths, int matches, int wins, int assists)
        {
            return new PlayerProfile(xp, kills, deaths, matches, wins, assists, Stats, PlaySeconds, _achievements, Cosmetics);
        }

        // プロフィールが項目として持つ数 (キルなど) は ProgressionLedger が経験値と一緒に数えるので、ここでは断る。
        public PlayerProfile WithCount(string stat, int count)
        {
            var id = RequireCountedStat(stat, nameof(stat));
            RequireNonNegative(count, nameof(count));
            if (CountOf(id) == count)
            {
                return this;
            }

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < _statIds.Length; i++)
            {
                counts[_statIds[i]] = _statCounts[i];
            }

            counts[id] = count;
            CopyStats(counts, out var ids, out var values);
            return new PlayerProfile(this, ids, values, PlaySeconds, _achievements, _cosmetics);
        }

        public PlayerProfile WithPlaySeconds(int playSeconds)
        {
            RequireNonNegative(playSeconds, nameof(playSeconds));
            return playSeconds == PlaySeconds ? this : new PlayerProfile(this, _statIds, _statCounts, playSeconds, _achievements, _cosmetics);
        }

        // null か空の Id で外す。外すのと着けるのを分けないのは、画面が選択肢の「無し」を null で渡すだけで済むため。
        public PlayerProfile WithCosmetic(CosmeticKind kind, string cosmeticId)
        {
            var index = CosmeticIndex(kind);
            var id = string.IsNullOrWhiteSpace(cosmeticId) ? null : cosmeticId.Trim();
            if (string.Equals(_cosmetics[index], id, StringComparison.Ordinal))
            {
                return this;
            }

            var cosmetics = (string[])_cosmetics.Clone();
            cosmetics[index] = id;
            return new PlayerProfile(this, _statIds, _statCounts, PlaySeconds, _achievements, cosmetics);
        }

        public PlayerProfile WithAchievement(string id)
        {
            var trimmed = RequireId(id, nameof(id));
            if (HasAchievement(trimmed))
            {
                return this;
            }

            var achievements = new string[_achievements.Length + 1];
            Array.Copy(_achievements, achievements, _achievements.Length);
            achievements[_achievements.Length] = trimmed;
            return new PlayerProfile(this, _statIds, _statCounts, PlaySeconds, achievements, _cosmetics);
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append('{');
            AppendInt(builder, _versionKey, Version).Append(',');
            AppendInt(builder, _xpKey, Xp).Append(',');
            AppendInt(builder, _killsKey, Kills).Append(',');
            AppendInt(builder, _assistsKey, Assists).Append(',');
            AppendInt(builder, _deathsKey, Deaths).Append(',');
            AppendInt(builder, _matchesKey, Matches).Append(',');
            AppendInt(builder, _winsKey, Wins).Append(',');
            SaveJson.AppendString(builder, _statsKey);
            builder.Append(":{");
            for (var i = 0; i < _statIds.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AppendInt(builder, _statIds[i], _statCounts[i]);
            }

            builder.Append("},");
            AppendInt(builder, _playSecondsKey, PlaySeconds).Append(',');
            SaveJson.AppendString(builder, _achievementsKey);
            builder.Append(":[");
            for (var i = 0; i < _achievements.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SaveJson.AppendString(builder, _achievements[i]);
            }

            builder.Append("],");
            SaveJson.AppendString(builder, _cosmeticsKey);
            builder.Append(":{");
            var first = true;
            for (var i = 0; i < _cosmeticKinds.Length; i++)
            {
                if (_cosmetics[i] == null)
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                SaveJson.AppendString(builder, _cosmeticKinds[i].ToString());
                builder.Append(':');
                SaveJson.AppendString(builder, _cosmetics[i]);
            }

            builder.Append("}}");
            return builder.ToString();
        }

        public static PlayerProfile FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (!(SaveJson.Parse(json) is Dictionary<string, object> root))
            {
                throw new FormatException("invalid profile data: the root must be an object");
            }

            // 版ごとに項目が違うので、バージョンは他の項目より先に確かめる。
            var version = ReadInt(root, _versionKey);
            if (version < OldestReadableVersion || version > CurrentVersion)
            {
                throw new FormatException(
                    $"unsupported profile data version {version.ToString(CultureInfo.InvariantCulture)} "
                    + $"(expected {OldestReadableVersion.ToString(CultureInfo.InvariantCulture)} to {CurrentVersion.ToString(CultureInfo.InvariantCulture)})");
            }

            var keys = KeysOf(version);
            foreach (var key in root.Keys)
            {
                if (Array.IndexOf(keys, key) < 0)
                {
                    throw new FormatException($"invalid profile data: unknown key '{key}'");
                }
            }

            var xp = ReadInt(root, _xpKey);
            var kills = ReadInt(root, _killsKey);
            var assists = version < 2 ? 0 : ReadInt(root, _assistsKey);
            var deaths = ReadInt(root, _deathsKey);
            var matches = ReadInt(root, _matchesKey);
            var wins = ReadInt(root, _winsKey);
            // 版 3 から 5 の rating は確かめてから捨てる。レートは SkillRecorder が skill のスロットに持つので、ここに持つと 2 か所に別の値が残る。
            if (version >= 3 && version <= 5 && ReadInt(root, _ratingKey) < 0)
            {
                throw new FormatException($"invalid profile data: {_ratingKey} must not be negative");
            }

            // 版 3 までは内訳と遊んだ時間を数えていないので 0 から始め、実績は次に条件を確かめたときに今の数から解き直す。
            var stats = version < 4 ? null : version < 7 ? ReadOldStats(root) : ReadStats(root, _statsKey);
            var playSeconds = version < 4 ? 0 : ReadInt(root, _playSecondsKey);
            var achievements = version < 4 ? null : ReadIds(root, _achievementsKey);

            // 版 4 までは見た目を着けられなかったので、何も着けていない状態から始める。
            var cosmetics = version < 5 ? null : ReadCosmetics(root, _cosmeticsKey);
            try
            {
                return new PlayerProfile(xp, kills, deaths, matches, wins, assists, stats, playSeconds, achievements, cosmetics);
            }
            catch (ArgumentException e)
            {
                // 値が範囲外などで組み立てられないのも、壊れたデータとして扱う。
                throw new FormatException("invalid profile data: " + e.Message, e);
            }
        }

        public bool Equals(PlayerProfile other)
        {
            return other != null
                && Xp == other.Xp
                && Kills == other.Kills
                && Assists == other.Assists
                && Deaths == other.Deaths
                && Matches == other.Matches
                && Wins == other.Wins
                && PlaySeconds == other.PlaySeconds
                && SameIds(_statIds, other._statIds)
                && SameCounts(_statCounts, other._statCounts)
                && SameIds(_achievements, other._achievements)
                && SameIds(_cosmetics, other._cosmetics);
        }

        public override bool Equals(object obj)
        {
            return obj is PlayerProfile other && Equals(other);
        }

        public override int GetHashCode()
        {
            var stats = new HashCode();
            for (var i = 0; i < _statIds.Length; i++)
            {
                stats.Add(_statIds[i], StringComparer.Ordinal);
                stats.Add(_statCounts[i]);
            }

            var achievements = new HashCode();
            foreach (var id in _achievements)
            {
                achievements.Add(id, StringComparer.Ordinal);
            }

            var cosmetics = new HashCode();
            foreach (var id in _cosmetics)
            {
                cosmetics.Add(id == null ? 0 : StringComparer.Ordinal.GetHashCode(id));
            }

            return HashCode.Combine(
                HashCode.Combine(Xp, Kills, Assists, Deaths, Matches, Wins),
                HashCode.Combine(stats.ToHashCode(), PlaySeconds, achievements.ToHashCode(), cosmetics.ToHashCode()));
        }

        public override string ToString()
        {
            var stats = new StringBuilder();
            for (var i = 0; i < _statIds.Length; i++)
            {
                if (i > 0)
                {
                    stats.Append(',');
                }

                stats.Append(_statIds[i]).Append(':').Append(_statCounts[i].ToString(CultureInfo.InvariantCulture));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "xp={0} kills={1} assists={2} deaths={3} matches={4} wins={5} stats={6} playSeconds={7} achievements={8}",
                Xp, Kills, Assists, Deaths, Matches, Wins, stats, PlaySeconds, string.Join(",", _achievements));
        }

        private static string[] KeysOf(int version)
        {
            switch (version)
            {
                case 1:
                    return _version1Keys;
                case 2:
                    return _version2Keys;
                case 3:
                    return _version3Keys;
                case 4:
                    return _version4Keys;
                case 5:
                    return _version5Keys;
                case 6:
                    return _version6Keys;
                default:
                    return _keys;
            }
        }

        private static string RequireCountedStat(string stat, string name)
        {
            var id = PlayerStat.Require(stat, name);
            if (PlayerStat.IsBuiltIn(id))
            {
                throw new ArgumentException(
                    name + " '" + id + "' is kept as its own item of the profile; ProgressionLedger counts it", name);
            }

            return id;
        }

        private static void CopyStats(IReadOnlyDictionary<string, int> stats, out string[] ids, out int[] counts)
        {
            if (stats == null || stats.Count == 0)
            {
                ids = Array.Empty<string>();
                counts = Array.Empty<int>();
                return;
            }

            var trimmed = new Dictionary<string, int>(stats.Count, StringComparer.Ordinal);
            foreach (var pair in stats)
            {
                var id = RequireCountedStat(pair.Key, nameof(stats));
                RequireNonNegative(pair.Value, nameof(stats));
                if (!trimmed.TryAdd(id, pair.Value))
                {
                    throw new ArgumentException("stats contains the id '" + id + "' twice", nameof(stats));
                }
            }

            var kept = new List<string>(trimmed.Count);
            foreach (var pair in trimmed)
            {
                if (pair.Value > 0)
                {
                    kept.Add(pair.Key);
                }
            }

            ids = kept.ToArray();
            Array.Sort(ids, StringComparer.Ordinal);
            counts = new int[ids.Length];
            for (var i = 0; i < ids.Length; i++)
            {
                counts[i] = trimmed[ids[i]];
            }
        }

        private static IReadOnlyDictionary<string, int> StatMap(string[] ids, int[] counts)
        {
            if (ids.Length == 0)
            {
                return _noStats;
            }

            var map = new Dictionary<string, int>(ids.Length, StringComparer.Ordinal);
            for (var i = 0; i < ids.Length; i++)
            {
                map.Add(ids[i], counts[i]);
            }

            return new ReadOnlyDictionary<string, int>(map);
        }

        private static string[] CopyAchievements(IReadOnlyList<string> achievements)
        {
            if (achievements == null || achievements.Count == 0)
            {
                return _noAchievements;
            }

            var copy = new string[achievements.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var id = RequireId(achievements[i], nameof(achievements));
                if (Array.IndexOf(copy, id, 0, i) >= 0)
                {
                    throw new ArgumentException("achievements contains the id '" + id + "' twice", nameof(achievements));
                }

                copy[i] = id;
            }

            return copy;
        }

        private static string[] CopyCosmetics(IReadOnlyDictionary<CosmeticKind, string> cosmetics)
        {
            var copy = new string[_cosmeticKinds.Length];
            if (cosmetics == null)
            {
                return copy;
            }

            foreach (var pair in cosmetics)
            {
                var index = CosmeticIndex(pair.Key);
                copy[index] = string.IsNullOrWhiteSpace(pair.Value) ? null : pair.Value.Trim();
            }

            return copy;
        }

        private static Dictionary<CosmeticKind, string> CosmeticMap(string[] cosmetics)
        {
            var map = new Dictionary<CosmeticKind, string>();
            for (var i = 0; i < _cosmeticKinds.Length; i++)
            {
                if (cosmetics[i] != null)
                {
                    map[_cosmeticKinds[i]] = cosmetics[i];
                }
            }

            return map;
        }

        private static int CosmeticIndex(CosmeticKind kind)
        {
            var index = Array.IndexOf(_cosmeticKinds, kind);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown cosmetic kind");
            }

            return index;
        }

        private static Dictionary<string, int> ReadOldStats(Dictionary<string, object> fields)
        {
            return new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { _oldHeadshotsStat, ReadInt(fields, _oldHeadshotsKey) },
                { _oldMeleeKillsStat, ReadInt(fields, _oldMeleeKillsKey) },
            };
        }

        private static Dictionary<string, int> ReadStats(Dictionary<string, object> fields, string key)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid profile data: missing '{key}'");
            }

            if (!(value is Dictionary<string, object> entries))
            {
                throw new FormatException($"invalid profile data: '{key}' must be an object");
            }

            var stats = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (!(entry.Value is long number) || number < int.MinValue || number > int.MaxValue)
                {
                    throw new FormatException($"invalid profile data: '{key}.{entry.Key}' must be a 32-bit integer");
                }

                // 前後の空白を削った Id で重なるものは、組み立てで重なりとして断る。
                stats.Add(entry.Key, (int)number);
            }

            return stats;
        }

        private static Dictionary<CosmeticKind, string> ReadCosmetics(Dictionary<string, object> fields, string key)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid profile data: missing '{key}'");
            }

            if (!(value is Dictionary<string, object> entries))
            {
                throw new FormatException($"invalid profile data: '{key}' must be an object");
            }

            var cosmetics = new Dictionary<CosmeticKind, string>();
            foreach (var entry in entries)
            {
                // 大文字小文字を区別し、数字も受けないのは、書くときの名前 (ToJson) と 1 対 1 にして、壊れた保存を黙って読み替えないため。
                if (!Enum.TryParse<CosmeticKind>(entry.Key, false, out var kind) || !string.Equals(kind.ToString(), entry.Key, StringComparison.Ordinal))
                {
                    throw new FormatException($"invalid profile data: '{key}' has the unknown kind '{entry.Key}'");
                }

                if (!(entry.Value is string id) || string.IsNullOrWhiteSpace(id))
                {
                    throw new FormatException($"invalid profile data: '{key}.{entry.Key}' must be a non-empty string");
                }

                cosmetics[kind] = id;
            }

            return cosmetics;
        }

        private static string RequireId(string id, string name)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException(name + " must not contain an empty id", name);
            }

            return id.Trim();
        }

        private static bool SameIds(string[] a, string[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (var i = 0; i < a.Length; i++)
            {
                if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool SameCounts(int[] a, int[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (var i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static StringBuilder AppendInt(StringBuilder builder, string key, int value)
        {
            SaveJson.AppendString(builder, key);
            return builder.Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static int ReadInt(Dictionary<string, object> fields, string key)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid profile data: missing '{key}'");
            }

            if (!(value is long number) || number < int.MinValue || number > int.MaxValue)
            {
                throw new FormatException($"invalid profile data: '{key}' must be a 32-bit integer");
            }

            return (int)number;
        }

        private static List<string> ReadIds(Dictionary<string, object> fields, string key)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                throw new FormatException($"invalid profile data: missing '{key}'");
            }

            if (!(value is List<object> items))
            {
                throw new FormatException($"invalid profile data: '{key}' must be an array");
            }

            var ids = new List<string>(items.Count);
            foreach (var item in items)
            {
                if (!(item is string id))
                {
                    throw new FormatException($"invalid profile data: '{key}' must hold only strings");
                }

                ids.Add(id);
            }

            return ids;
        }

        private static void RequireNonNegative(int value, string name)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must not be negative");
            }
        }
    }
}
