using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Navigation;

namespace Rts.Core
{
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
        public static PathFollowStatus Approach(Game game, Unit unit, ref PathFollower path, Func<Cell, bool> isGoal)
        {
            if (path == null)
            {
                var cells = Find(game, Cell.Containing(unit.Position), isGoal);
                if (cells == null)
                {
                    return PathFollowStatus.Blocked;
                }

                var centers = new List<Vector2>(cells.Count);
                foreach (var cell in cells)
                {
                    centers.Add(cell.Center);
                }

                path = new PathFollower(centers);
            }

            var position = unit.Position;
            var result = path.Advance(ref position, unit.Spec.Speed * game.TickSeconds, center => game.IsOpen(Cell.Containing(center)));
            unit.Position = position;
            if (result == PathFollowStatus.Blocked)
            {
                path = null;
                return PathFollowStatus.Moving;
            }

            return result;
        }
    }
}
