using System.Collections.Generic;
using System.Numerics;
using GameKit.Navigation;

namespace Rts.Core
{
    // 1 つの命令を受けた組の隊形。組の誰かが命令を始めた刻みに、そのときの位置で全員の場所を決める。
    internal sealed class MovePlan
    {
        public List<Unit> Members { get; } = new List<Unit>();

        public Dictionary<int, Vector2> Slots { get; } = new Dictionary<int, Vector2>();

        public bool Built { get; set; }

        public Cell Anchor { get; set; }
    }
}
