using UnityEngine;

namespace Rpg.Runtime
{
    // 戦う者 1 人分の見せる物。名前は TextLookup で引いた後のもの。
    public readonly struct BattlerRow
    {
        public BattlerRow(
            string id, string name, int hp, int maxHp, int mp, int maxMp, bool isDown, bool isActing, bool isTargeted, Vector2? viewport = null)
        {
            Id = id ?? string.Empty;
            Name = name ?? string.Empty;
            Hp = hp;
            MaxHp = maxHp;
            Mp = mp;
            MaxMp = maxMp;
            IsDown = isDown;
            IsActing = isActing;
            IsTargeted = isTargeted;
            Viewport = viewport;
        }

        public string Id { get; }

        public string Name { get; }

        public int Hp { get; }

        public int MaxHp { get; }

        public int Mp { get; }

        public int MaxMp { get; }

        public bool IsDown { get; }

        // 指示を選んでいるか、今の出来事で動いている
        public bool IsActing { get; }

        // 相手を選ぶ一覧で指されているか、今の出来事で受けている
        public bool IsTargeted { get; }

        // 敵の頭の上の、カメラのビューポートでの位置 (左下が 0、右上が 1)。仲間とカメラに映っていない敵は null
        public Vector2? Viewport { get; }
    }
}
