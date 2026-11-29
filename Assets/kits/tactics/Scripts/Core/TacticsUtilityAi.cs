using System;
using System.Collections.Generic;

namespace Tactics.Core
{
    // 敵 1 体ごとに、移動範囲の止まれるマスと、そこから攻められる相手 (攻めないのも含む) の組を、種類の aiId で引いた TacticsAiSpec の重みで点数にし、
    // 最も高い組を手にする。乱数も前の手の記憶も持たないのは、同じ盤なら同じ手になり、テストでも遊びでも手が揺れないようにするため。
    //
    // 点数 = 与ダメージ × damageWeight + 撃破 × killWeight + 近づき × approachWeight − 受ける危険 × dangerWeight
    // - 与ダメージは相手の残りの体力で止める。削り切れない分まで数えると、倒せる弱い相手より硬い相手を選んでしまうため。
    // - 受ける危険は、そのマスを次の自軍フェーズで攻められる相手ごとに 1 と見込みダメージを足し、攻めた相手の反撃のダメージも足す。
    //   数の 1 を足すのは、最小ダメージが 0 のルールでも、囲まれるマスを避けさせるため。倒す相手の分は、もう攻めてこないので引く。
    // - 近づきは、最も近い相手までの距離から自分の最大射程を引いた残り (射程に入るまでの歩数) が、今のマスより何マス縮むか。
    //   距離そのものにしないのは、射程の長い種類が射程の内側まで詰めて、反撃を受けるマスへ寄らないようにするため。
    public sealed class TacticsUtilityAi : ITacticsPlanner
    {
        public TacticsPlan Plan(TacticsGame game, TacticsUnit unit)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            // 倒れたユニットでも先に引くのは、別の試合のユニットを TacticsGame の確かめで断らせるため。
            var range = game.Reachable(unit);
            if (unit.IsDead)
            {
                return new TacticsPlan(unit.Cell);
            }

            var profile = game.Content.AiOf(unit.Kind);
            var stops = new List<TacticsCell>(range.Stops);
            stops.Sort((a, b) => CompareStops(range, a, b));

            var targets = new List<IReadOnlyList<TacticsUnit>>(stops.Count);
            var canStrike = false;
            foreach (var cell in stops)
            {
                var found = game.TargetsFrom(unit, cell);
                targets.Add(found);
                canStrike |= found.Count > 0;
            }

            if (profile.WaitUntilInRange && !canStrike)
            {
                return new TacticsPlan(unit.Cell);
            }

            var threats = Threats(game, unit);
            var startGap = GapToRange(unit, unit.Cell, threats);
            var contributions = new double[threats.Count];

            // 移動コストの小さい順、同じコストなら行ごとに左から見て、点数が上回ったときだけ置き換える。先に見た組が同点を取り、同じ盤なら同じ手になるため。
            // 同じマスでは攻めない手を先に見るので、重みが全部 0 なら動かず待機する。
            var bestScore = double.NegativeInfinity;
            var bestCell = unit.Cell;
            TacticsUnit bestTarget = null;
            for (var i = 0; i < stops.Count; i++)
            {
                var cell = stops[i];
                var danger = Danger(game, unit, cell, threats, contributions);
                var approach = startGap - GapToRange(unit, cell, threats);
                var baseScore = (profile.ApproachWeight * (double)approach) - (profile.DangerWeight * danger);
                if (baseScore > bestScore)
                {
                    bestScore = baseScore;
                    bestCell = cell;
                    bestTarget = null;
                }

                foreach (var target in targets[i])
                {
                    var forecast = game.Forecast(unit, cell, target);
                    var dealt = Math.Min(forecast.Damage, target.Health.Current);
                    var taken = forecast.Counters ? Math.Min(forecast.CounterDamage, unit.Health.Current) : 0;
                    var spared = forecast.Kills ? ContributionOf(target, threats, contributions) : 0d;
                    var score = baseScore
                        + (profile.DamageWeight * (double)dealt)
                        + (forecast.Kills ? profile.KillWeight : 0d)
                        - (profile.DangerWeight * (taken - spared));
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestCell = cell;
                        bestTarget = target;
                    }
                }
            }

            return new TacticsPlan(bestCell, bestTarget);
        }

        // 相手ごとの、次の自軍フェーズに止まれるマス。動く敵 (unit) はどこへ動くかがまだ決まっていないので、ふさぐユニットから外して数える。
        private static List<Threat> Threats(TacticsGame game, TacticsUnit unit)
        {
            var threats = new List<Threat>();
            foreach (var other in game.Units)
            {
                if (other.IsDead || other.Team == unit.Team)
                {
                    continue;
                }

                var occupied = new Dictionary<TacticsCell, TacticsTeam>();
                foreach (var blocker in game.Units)
                {
                    if (blocker != unit && blocker != other && !blocker.IsDead)
                    {
                        occupied[blocker.Cell] = blocker.Team;
                    }
                }

                var reach = TacticsPathing.Reachable(game.Board, other.Cell, other.Kind.Move, other.Team, occupied);
                threats.Add(new Threat(other, reach));
            }

            return threats;
        }

        // contributions には相手ごとの危険を入れる。倒す相手の分を後で引けるようにするため。
        private static double Danger(TacticsGame game, TacticsUnit unit, TacticsCell cell, List<Threat> threats, double[] contributions)
        {
            var defense = game.Board.TerrainAt(cell).Defense;
            var total = 0d;
            for (var i = 0; i < threats.Count; i++)
            {
                var threat = threats[i];
                if (!Threatens(threat, cell))
                {
                    contributions[i] = 0d;
                    continue;
                }

                var damage = TacticsCombat.Damage(game.Rules, threat.Unit.Kind, unit.Kind, defense);
                contributions[i] = 1d + Math.Min(damage, unit.Health.Current);
                total += contributions[i];
            }

            return total;
        }

        private static bool Threatens(Threat threat, TacticsCell cell)
        {
            foreach (var stop in threat.Reach.Stops)
            {
                if (stop != cell && TacticsCombat.InRange(threat.Unit.Kind, stop, cell))
                {
                    return true;
                }
            }

            return false;
        }

        private static double ContributionOf(TacticsUnit target, List<Threat> threats, double[] contributions)
        {
            for (var i = 0; i < threats.Count; i++)
            {
                if (threats[i].Unit == target)
                {
                    return contributions[i];
                }
            }

            return 0d;
        }

        private static int GapToRange(TacticsUnit unit, TacticsCell cell, List<Threat> threats)
        {
            if (threats.Count == 0)
            {
                return 0;
            }

            var nearest = int.MaxValue;
            foreach (var threat in threats)
            {
                nearest = Math.Min(nearest, cell.DistanceTo(threat.Unit.Cell));
            }

            return Math.Max(0, nearest - unit.Kind.MaxRange);
        }

        private static int CompareStops(TacticsRange range, TacticsCell a, TacticsCell b)
        {
            var byCost = range.Steps[a].Cost.CompareTo(range.Steps[b].Cost);
            if (byCost != 0)
            {
                return byCost;
            }

            var byRow = a.Y.CompareTo(b.Y);
            return byRow != 0 ? byRow : a.X.CompareTo(b.X);
        }

        private sealed class Threat
        {
            public Threat(TacticsUnit unit, TacticsRange reach)
            {
                Unit = unit;
                Reach = reach;
            }

            public TacticsUnit Unit { get; }

            public TacticsRange Reach { get; }
        }
    }
}
