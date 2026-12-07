using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    // 勝ち抜き戦の並び (tournament.json) は調整値として読み、誤りは TuningJsonException で場所付きで断る。
    // 進み具合のセーブは版を持ち、読めなければ FormatException で断る。
    public static class TournamentJson
    {
        public const int CurrentVersion = 1;

        // 本体のスロット名は '.' を使えない (SaveSlotInfoSlots.IsValidBodySlot) ので '-' でつなぐ。
        public const string DefaultSlot = "arena-tournament";

        public const string RoundsItem = "rounds";

        public const string RobotIdItem = "robotId";
        public const string OpponentsItem = "opponents";
        public const string AlliesItem = "allies";
        public const string StageIdItem = "stageId";
        public const string RewardPartIdItem = "rewardPartId";

        public const string VersionItem = "version";
        public const string ClearedItem = "cleared";

        private const string _kind = "arena tournament JSON";
        private const string _saveKind = "arena tournament save JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { RoundsItem };

        public static IReadOnlyList<string> RoundItemNames { get; } = new[] { RobotIdItem, OpponentsItem, AlliesItem, StageIdItem, RewardPartIdItem };

        public static IReadOnlyList<string> SaveItemNames { get; } = new[] { VersionItem, ClearedItem };

        // rounds を書かなければ既定の並びを使う。空の配列を断るのは、回が無いと始めた時点で優勝になるため。
        // 各回の id は content の機体・ステージ・パーツと照らし、勝ち進んだ先で止まるのを読み込みで断る。
        public static Tournament Parse(string text, string sourceName, Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var rounds = SpecJsonReader.ReadList(fields, RoundsItem, RoundItemNames, ReadRound);
                if (rounds == null)
                {
                    foreach (var round in Tournament.Default.Rounds)
                    {
                        var problem = Tournament.ProblemOf(round, content, out _);
                        if (problem != null)
                        {
                            // 書いていない既定の並びを項目のパスで示すと、ファイルに無い場所を探させるので、rounds を書くよう促す。
                            throw fields.Rejected(null, "the built-in tournament does not fit (" + problem + "); write " + RoundsItem);
                        }
                    }

                    return Tournament.Default;
                }

                if (rounds.Count == 0)
                {
                    throw fields.Rejected(fields.ItemPath(RoundsItem), "a tournament needs at least one round; leave " + RoundsItem + " out to use the built-in tournament");
                }

                for (var i = 0; i < rounds.Count; i++)
                {
                    var problem = Tournament.ProblemOf(rounds[i], content, out var item);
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

        // 所持 (OwnedPartsJson.OpenSaves) と別の SaveBundle にするのは、SaveBundle が本体を 1 つの判定でしか確かめられず、
        // 所持の判定では進み具合の本体を壊れたものとして扱ってしまうため。回を減らした並びでは、超えて進んだセーブを前の世代から戻させる。
        public static SaveBundle OpenSaves(ISaveStorage storage, BackupSaveSpec spec, Tournament tournament, Action<string> log)
        {
            if (tournament == null)
            {
                throw new ArgumentNullException(nameof(tournament));
            }

            return new SaveBundle(storage, spec, text => CanRead(text, tournament), log);
        }

        // 進み具合は場に置いた物の状態を持たないので、配置物の状態は空の台帳で書く。
        public static void Save(SaveBundle saves, TournamentProgress progress, string slot = DefaultSlot)
        {
            if (saves == null)
            {
                throw new ArgumentNullException(nameof(saves));
            }

            saves.Write(slot, Write(progress), new WorldStateLedger());
        }

        // 所持を先に書くのは、2 つ目の書き込みの前に止まっても、報酬を持ったまま同じ回をもう一度戦うだけで済ませるため。
        // 逆の順だと、進んだのに報酬を持っていないセーブが残り、その報酬を二度と手に入れられなくなる。
        public static void SaveResult(
            SaveBundle partsSaves, SaveBundle progressSaves, TournamentResult result, string partsSlot = OwnedPartsJson.DefaultSlot, string progressSlot = DefaultSlot)
        {
            if (partsSaves == null)
            {
                throw new ArgumentNullException(nameof(partsSaves));
            }

            if (progressSaves == null)
            {
                throw new ArgumentNullException(nameof(progressSaves));
            }

            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            OwnedPartsJson.Save(partsSaves, result.Owned, partsSlot);
            Save(progressSaves, result.Progress, progressSlot);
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

        // 相手は robotId 1 つか opponents の一覧のどちらかで書く。robotId だけの回は 1 対 1 の今までの書き方のまま読む。
        private static TournamentRound ReadRound(ServerDataJson.Fields fields)
        {
            var hasRobot = fields.Has(RobotIdItem);
            var hasOpponents = fields.Has(OpponentsItem);
            if (hasRobot && hasOpponents)
            {
                throw fields.Rejected(fields.ItemPath(OpponentsItem), "write the opponents either as " + RobotIdItem + " or as " + OpponentsItem + ", not both");
            }

            var stageId = SpecJsonReader.RequireText(fields, StageIdItem);
            var rewardPartId = fields.ReadString(RewardPartIdItem, null);
            var allies = SpecJsonReader.ReadStrings(fields, AlliesItem);
            if (!hasOpponents)
            {
                return new TournamentRound(SpecJsonReader.RequireText(fields, RobotIdItem), stageId, rewardPartId, allies);
            }

            return new TournamentRound(SpecJsonReader.ReadStrings(fields, OpponentsItem), stageId, rewardPartId, allies);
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
