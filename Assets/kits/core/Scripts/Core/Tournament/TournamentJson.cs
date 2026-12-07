using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 勝ち抜き戦の並び (tournament.json) は調整値として読み、誤りは TuningJsonException で場所付きで断る。
    // 進み具合のセーブは版を持ち、読めなければ FormatException で断る。
    public static class TournamentJson
    {
        public const int CurrentVersion = 1;

        // 本体のスロット名は '.' を使えない (SaveSlotInfoSlots.IsValidBodySlot) ので、ゲームごとに分けるときは '-' でつなぐ。
        public const string DefaultSlot = "tournament";

        public const string RoundsItem = "rounds";

        public const string OpponentIdsItem = "opponentIds";
        public const string AllyIdsItem = "allyIds";
        public const string StageIdItem = "stageId";
        public const string RewardItemIdItem = "rewardItemId";

        public const string VersionItem = "version";
        public const string ClearedItem = "cleared";

        private const string _kind = "tournament JSON";
        private const string _saveKind = "tournament save JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { RoundsItem };

        public static IReadOnlyList<string> RoundItemNames { get; } = new[] { OpponentIdsItem, AllyIdsItem, StageIdItem, RewardItemIdItem };

        public static IReadOnlyList<string> SaveItemNames { get; } = new[] { VersionItem, ClearedItem };

        // rounds を書かなければ fallback を使い、fallback も無ければ rounds を書くよう断る。空の配列を断るのは、回が無いと始めた時点で優勝になるため。
        // 各回の id は lookup と照らし、勝ち進んだ先で止まるのを読み込みで断る。
        public static Tournament Parse(string text, string sourceName, TournamentLookup lookup, Tournament fallback = null)
        {
            if (lookup == null)
            {
                throw new ArgumentNullException(nameof(lookup));
            }

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                if (fallback == null)
                {
                    fields.Require(RoundsItem);
                }

                var rounds = SpecJsonReader.ReadList(fields, RoundsItem, RoundItemNames, ReadRound);
                if (rounds == null)
                {
                    foreach (var round in fallback.Rounds)
                    {
                        var problem = Tournament.ProblemOf(round, lookup, out _);
                        if (problem != null)
                        {
                            // 書いていない既定の並びを項目のパスで示すと、ファイルに無い場所を探させるので、rounds を書くよう促す。
                            throw fields.Rejected(null, "the built-in tournament does not fit (" + problem + "); write " + RoundsItem);
                        }
                    }

                    return fallback;
                }

                if (rounds.Count == 0)
                {
                    throw fields.Rejected(fields.ItemPath(RoundsItem), "a tournament needs at least one round");
                }

                for (var i = 0; i < rounds.Count; i++)
                {
                    var problem = Tournament.ProblemOf(rounds[i], lookup, out var item);
                    if (problem != null)
                    {
                        throw fields.Rejected(fields.ElementPath(RoundsItem, i) + "." + item, problem);
                    }
                }

                return new Tournament(rounds);
            });
        }

        public static string Write(TournamentProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, CurrentVersion);
            writer.Int(ClearedItem, progress.Cleared);
            return writer.Finish();
        }

        // 今の並びの回の数を超えて勝ち進んだセーブは、項目の場所を付けた FormatException で断る。
        public static TournamentProgress Read(string text, string sourceName, Tournament tournament)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (tournament == null)
            {
                throw new ArgumentNullException(nameof(tournament));
            }

            var source = ServerDataJson.SourceOf(sourceName, _saveKind);
            try
            {
                var node = ServerDataJson.ParseDocument(text, source, _saveKind);
                CheckVersion(node, source);
                var root = new ServerDataJson.Fields(source, _saveKind, node, string.Empty, SaveItemNames);
                var cleared = root.ToInt(ClearedItem, root.Require(ClearedItem));
                if (cleared < 0 || cleared > tournament.Rounds.Count)
                {
                    throw root.Rejected(ClearedItem, "is " + cleared + ", but the tournament has " + tournament.Rounds.Count + " rounds");
                }

                return new TournamentProgress(tournament, cleared);
            }
            catch (ServerDataJsonException e)
            {
                throw new FormatException(e.Message, e);
            }
        }

        public static bool CanRead(string text, Tournament tournament)
        {
            if (text == null)
            {
                return false;
            }

            try
            {
                Read(text, null, tournament);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // 所持など他のセーブと別の SaveBundle にするのは、SaveBundle が本体を 1 つの判定でしか確かめられず、
        // 他の判定では進み具合の本体を壊れたものとして扱ってしまうため。回を減らした並びでは、超えて進んだセーブを前の世代から戻させる。
        public static SaveBundle OpenSaves(ISaveStorage storage, BackupSaveSpec spec, Tournament tournament, Action<string> log)
        {
            if (tournament == null)
            {
                throw new ArgumentNullException(nameof(tournament));
            }

            return new SaveBundle(storage, spec, text => CanRead(text, tournament), log);
        }

        // 報酬を所持に足すゲームは、所持を先に書いてから進み具合を書く。逆の順だと、途中で止まったとき
        // 進んだのに報酬を持っていないセーブが残り、その報酬を二度と手に入れられなくなる。
        // 進み具合は場に置いた物の状態を持たないので、配置物の状態は空の台帳で書く。
        public static void Save(SaveBundle saves, TournamentProgress progress, string slot = DefaultSlot)
        {
            if (saves == null)
            {
                throw new ArgumentNullException(nameof(saves));
            }

            saves.Write(slot, Write(progress), new WorldStateLedger());
        }

        // セーブが無い・どの世代も読めないときは false を返し、呼ぶ側に最初の回から始めさせる。
        // OpenSaves で開いていない SaveBundle が読めない本体を返したときは FormatException を投げる。
        public static bool TryLoad(SaveBundle saves, Tournament tournament, out TournamentProgress progress, string slot = DefaultSlot)
        {
            if (saves == null)
            {
                throw new ArgumentNullException(nameof(saves));
            }

            if (tournament == null)
            {
                throw new ArgumentNullException(nameof(tournament));
            }

            progress = null;
            if (!saves.TryRead(slot, out var text, out _))
            {
                return false;
            }

            progress = Read(text, slot, tournament);
            return true;
        }

        private static TournamentRound ReadRound(ServerDataJson.Fields fields)
        {
            fields.Require(OpponentIdsItem);
            return new TournamentRound(
                SpecJsonReader.ReadStrings(fields, OpponentIdsItem),
                SpecJsonReader.ReadStrings(fields, AllyIdsItem),
                SpecJsonReader.RequireText(fields, StageIdItem),
                fields.ReadString(RewardItemIdItem, null));
        }

        // 版の違うセーブは項目の名前も違いうるので、知らない項目として断る前に版を確かめる。
        private static void CheckVersion(JsonNode node, string source)
        {
            var known = new List<string>();
            if (node.Kind == JsonNodeKind.Object)
            {
                foreach (var member in node.Members)
                {
                    known.Add(member.Key);
                }
            }

            var fields = new ServerDataJson.Fields(source, _saveKind, node, string.Empty, known);
            var version = fields.ToInt(VersionItem, fields.Require(VersionItem));
            if (version != CurrentVersion)
            {
                throw fields.Rejected(VersionItem, "is " + version + ", but only version " + CurrentVersion + " can be read");
            }
        }
    }
}
