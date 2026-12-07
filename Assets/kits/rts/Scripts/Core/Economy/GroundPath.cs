using System;
using System.Collections.Generic;
using GameKit.Navigation;

namespace Rts.Core
{
    internal enum WalkResult
    {
        Moving,
        Arrived,
        Blocked,
    }

    // 作業員が置き場・建物の隣まで歩く道。移動の命令が来るまで、経済の命令が自分で歩くための最小のもの。
    // 道は建物を回り込む CellRoute で引き、通れるマスは地形が通れて建物の無いマスとする。
    internal static class GroundPath
    {
        // 長方形 (建物の占めるマスや置き場のマス) に辺か角で接する、通れるマス。
        public static Func<Cell, bool> Beside(Game game, Cell origin, int width, int height)
        {
            return CellRoute.Beside(origin, width, height, game.IsOpen);
        }

        // start の次のマスから、いちばん近い goal のマスまで。start が goal なら空、行けなければ null。
        public static List<Cell> Find(Game game, Cell start, Func<Cell, bool> isGoal)
        {
            return CellRoute.Find(game.Grid.Width, game.Grid.Height, start, game.IsOpen, isGoal);
        }

        // 道が無ければ引いてから 1 刻み分歩く。行ける道が無ければ Blocked を返す。途中でふさがれたら道を捨て、次の刻みに引き直す。
        public static WalkResult Approach(Game game, Unit unit, ref List<Cell> path, Func<Cell, bool> isGoal)
        {
            if (path == null)
            {
                path = Find(game, Cell.Containing(unit.Position), isGoal);
                if (path == null)
                {
                    return WalkResult.Blocked;
                }
            }

            var result = Walk(game, unit, path);
            if (result == WalkResult.Blocked)
            {
                path = null;
                return WalkResult.Moving;
            }

            return result;
        }

        // 1 刻みに歩ける長さだけ道をたどる。道のマスが途中でふさがれたら Blocked を返し、呼ぶ側に道を引き直させる。
        public static WalkResult Walk(Game game, Unit unit, List<Cell> path)
        {
            var budget = unit.Spec.Speed * game.TickSeconds;
            while (path.Count > 0)
            {
                if (!game.IsOpen(path[0]))
                {
                    return WalkResult.Blocked;
                }

                var offset = path[0].Center - unit.Position;
                var distance = offset.Length();
                if (distance <= budget)
                {
                    unit.Position = path[0].Center;
                    budget -= distance;
                    path.RemoveAt(0);
                    continue;
                }

                unit.Position += offset * (budget / distance);
                return WalkResult.Moving;
            }

            return WalkResult.Arrived;
        }
    }
}
