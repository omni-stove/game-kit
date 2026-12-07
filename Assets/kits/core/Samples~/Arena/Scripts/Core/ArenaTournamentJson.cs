using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // arena の勝ち抜き戦の並び (tournament.json) を core の Tournament に読み、誤りは TuningJsonException で場所付きで断る。
    // core の TournamentJson.Parse を使わないのは、tournament.json の項目名 (robotId・opponents・allies・rewardPartId) を、
    // 出している data と遊び手の書いたファイルのまま読むため。進み具合のセーブは core の TournamentJson で読み書きする。
    public static class ArenaTournamentJson
    {
        // 本体のスロット名は '.' を使えない (SaveSlotInfoSlots.IsValidBodySlot) ので '-' でつなぐ。今までのセーブを読めるよう名前を変えない。
        public const string DefaultSlot = "arena-tournament";

        public const string RoundsItem = "rounds";

        public const string RobotIdItem = "robotId";
        public const string OpponentsItem = "opponents";
        public const string AlliesItem = "allies";
        public const string StageIdItem = "stageId";
        public const string RewardPartIdItem = "rewardPartId";

        private const string _kind = "arena tournament JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { RoundsItem };

        public static IReadOnlyList<string> RoundItemNames { get; } = new[] { RobotIdItem, OpponentsItem, AlliesItem, StageIdItem, RewardPartIdItem };

        // rounds を書かなければ既定の並び (ArenaTournament.Default) を使う。空の配列を断るのは、回が無いと始めた時点で優勝になるため。
        // 各回の id は content の機体・ステージ・パーツと照らし、勝ち進んだ先で止まるのを読み込みで断る。
        public static Tournament Parse(string text, string sourceName, Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var rounds = SpecJsonReader.ReadList(fields, RoundsItem, RoundItemNames, round => ReadRound(round, content));
                if (rounds == null)
                {
                    foreach (var round in ArenaTournament.Default.Rounds)
                    {
                        var problem = ArenaTournament.ProblemOf(round, content, false, out _);
                        if (problem != null)
                        {
                            // 書いていない既定の並びを項目のパスで示すと、ファイルに無い場所を探させるので、rounds を書くよう促す。
                            throw fields.Rejected(null, "the built-in tournament does not fit (" + problem + "); write " + RoundsItem);
                        }
                    }

                    return ArenaTournament.Default;
                }

                if (rounds.Count == 0)
                {
                    throw fields.Rejected(fields.ItemPath(RoundsItem), "a tournament needs at least one round; leave " + RoundsItem + " out to use the built-in tournament");
                }

                return new Tournament(rounds);
            });
        }

        // 所持を先に書くのは、2 つ目の書き込みの前に止まっても、報酬を持ったまま同じ回をもう一度戦うだけで済ませるため。
        // 逆の順だと、進んだのに報酬を持っていないセーブが残り、その報酬を二度と手に入れられなくなる。
        public static void SaveResult(
            SaveBundle partsSaves,
            SaveBundle progressSaves,
            Holdings owned,
            TournamentProgress progress,
            string partsSlot = HoldingsJson.DefaultSlot,
            string progressSlot = DefaultSlot)
        {
            if (partsSaves == null)
            {
                throw new ArgumentNullException(nameof(partsSaves));
            }

            if (progressSaves == null)
            {
                throw new ArgumentNullException(nameof(progressSaves));
            }

            if (owned == null)
            {
                throw new ArgumentNullException(nameof(owned));
            }

            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            HoldingsJson.Save(partsSaves, owned, partsSlot);
            TournamentJson.Save(progressSaves, progress, progressSlot);
        }

        // 相手は robotId 1 つか opponents の一覧のどちらかで書く。robotId だけの回は 1 対 1 の今までの書き方のまま読む。
        // 合わない id はこの回の項目の場所で断る。並びを読み終えてから Tournament.Check で照らすと、どの項目の誤りかを示せないため。
        private static TournamentRound ReadRound(ServerDataJson.Fields fields, Content content)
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
            var opponents = hasOpponents ? SpecJsonReader.ReadStrings(fields, OpponentsItem) : new List<string> { SpecJsonReader.RequireText(fields, RobotIdItem) };

            TournamentRound round;
            try
            {
                round = new TournamentRound(opponents, allies, stageId, rewardPartId);
            }
            catch (ArgumentException e)
            {
                // core の回は引数名を core の項目名で示すので、ここで tournament.json の項目名に置き換える。
                throw fields.Rejected(fields.ItemPath(ItemOf(e.ParamName, !hasOpponents)), e.Message, e);
            }

            var problem = ArenaTournament.ProblemOf(round, content, !hasOpponents, out var item);
            if (problem != null)
            {
                throw fields.Rejected(fields.ItemPath(item), problem);
            }

            return round;
        }

        private static string ItemOf(string paramName, bool singleOpponent)
        {
            if (string.Equals(paramName, TournamentJson.OpponentIdsItem, StringComparison.Ordinal))
            {
                return singleOpponent ? RobotIdItem : OpponentsItem;
            }

            if (string.Equals(paramName, TournamentJson.AllyIdsItem, StringComparison.Ordinal))
            {
                return AlliesItem;
            }

            if (string.Equals(paramName, TournamentJson.RewardItemIdItem, StringComparison.Ordinal))
            {
                return RewardPartIdItem;
            }

            return StageIdItem;
        }
    }
}
