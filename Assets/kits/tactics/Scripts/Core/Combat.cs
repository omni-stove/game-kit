using System;
using System.Globalization;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 攻める側のマスを引数で受けるのは、AI が移動先の候補ごとに「そこから攻めたら」を確かめられるようにするため。
    public static class Combat
    {
        // decimal は 7.9e28 までしか持てないので、ルールに大きな倍率が書かれても変換で落ちないよう、どの体力も一撃で削り切る大きさで止める。
        private const float _maxCounterMultiplier = 1e6f;

        public static bool InRange(UnitSpec kind, Cell from, Cell target)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            var distance = from.DistanceTo(target);
            return distance >= kind.MinRange && distance <= kind.MaxRange;
        }

        public static int Damage(RulesSpec rules, UnitSpec attacker, UnitSpec defender, int terrainDefense)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (attacker == null)
            {
                throw new ArgumentNullException(nameof(attacker));
            }

            if (defender == null)
            {
                throw new ArgumentNullException(nameof(defender));
            }

            // 地形の補正は防御に足してから比率を掛ける。地形だけ比率の外に置くと、防御の比率を下げても地形の効きが変わらなくなるため。
            return rules.DamageFormula.Damage(attacker.Attack, (double)defender.Defense + terrainDefense);
        }

        // 倍率を decimal に直してから切り捨てる。float の 0.7 は 0.69999998 なので、10 × 0.7 を float のまま切り捨てると 6 になるため。
        // (decimal) へのキャストでなく文字列を経るのは、.NET の版によってキャストが 0.69999998 をそのまま残し、同じく 6 になるため。
        public static int CounterDamage(RulesSpec rules, UnitSpec counterer, UnitSpec target, int terrainDefense)
        {
            var full = Damage(rules, counterer, target, terrainDefense);
            var scaled = Math.Floor(full * ToDecimal(Math.Min(rules.CounterMultiplier, _maxCounterMultiplier)));
            return scaled >= int.MaxValue ? int.MaxValue : (int)scaled;
        }

        private static decimal ToDecimal(float value)
        {
            return decimal.Parse(value.ToString(CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public static Forecast Forecast(RulesSpec rules, Board board, Unit attacker, Cell from, Unit defender)
        {
            if (attacker == null)
            {
                throw new ArgumentNullException(nameof(attacker));
            }

            if (defender == null)
            {
                throw new ArgumentNullException(nameof(defender));
            }

            return Forecast(
                rules,
                board,
                attacker.Kind,
                from,
                attacker.Health.Current,
                defender.Kind,
                defender.Cell,
                defender.Health.Current);
        }

        // 射程の中かは確かめない。射程の外から呼ぶのは誤りで、それを断るのは操作を受ける Game の役目にするため。
        public static Forecast Forecast(
            RulesSpec rules,
            Board board,
            UnitSpec attacker,
            Cell from,
            int attackerHealth,
            UnitSpec defender,
            Cell defenderCell,
            int defenderHealth)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (defender == null)
            {
                throw new ArgumentNullException(nameof(defender));
            }

            var damage = Damage(rules, attacker, defender, board.TerrainAt(defenderCell).Defense);
            var kills = damage >= defenderHealth;
            var counters = rules.CounterAttack && !kills && InRange(defender, defenderCell, from);
            var counterDamage = counters ? CounterDamage(rules, defender, attacker, board.TerrainAt(from).Defense) : 0;
            var counterKills = counters && counterDamage >= attackerHealth;
            return new Forecast(damage, kills, counters, counterDamage, counterKills);
        }
    }
}
