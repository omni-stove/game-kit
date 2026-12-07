using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    // 色を見分けにくい人向けの組 (ColorPalette.RedGreen・ColorPalette.BlueYellow) は、
    // 色だけに頼らないよう MarkOf で味方と敵に違う形の印を付ける。
    public sealed class TeamPalette
    {
        public const string DefaultFriendlyMark = "◆";

        public const string DefaultEnemyMark = "▲";

        private static readonly PaletteColor _neutral = new PaletteColor(0.85f, 0.85f, 0.85f);

        // 今までの見た目と同じ色にする。
        public static TeamPalette Standard { get; } = new TeamPalette(
            ColorPalette.Standard,
            new PaletteColor(0.25f, 0.5f, 1f),
            new PaletteColor(1f, 0.3f, 0.25f),
            _neutral,
            PaletteColor.FromBytes(255, 70, 60),
            new PaletteColor(1f, 0.65f, 0.1f),
            new PaletteColor(1f, 0.15f, 0.1f),
            new PaletteColor(1f, 0.82f, 0.31f),
            new PaletteColor(0.2f, 0.8f, 0.3f),
            false,
            new[]
            {
                new PaletteColor(0.2f, 0.5f, 0.95f),
                new PaletteColor(0.9f, 0.28f, 0.22f),
                new PaletteColor(0.95f, 0.85f, 0.2f),
                new PaletteColor(0.3f, 0.85f, 0.4f),
                new PaletteColor(0.75f, 0.4f, 0.9f),
                new PaletteColor(0.95f, 0.55f, 0.15f),
            });

        // 1 型・2 型色覚では赤と緑の軸が潰れ、青と黄の軸は残るので、味方を空色・敵を橙にして明るさも離す (Okabe-Ito の配色)。
        // 強調は橙と明るさの違う黄にする。
        // 目的の物 (明るい黄) と危険 (暗い朱色) は明るさで、競合 (赤紫) と解除済み (青) は青と黄の軸で分ける。

        public static TeamPalette RedGreen { get; } = new TeamPalette(
            ColorPalette.RedGreen,
            PaletteColor.FromBytes(86, 180, 233),
            PaletteColor.FromBytes(230, 159, 0),
            _neutral,
            PaletteColor.FromBytes(240, 228, 66),
            PaletteColor.FromBytes(240, 228, 66),
            PaletteColor.FromBytes(213, 94, 0),
            PaletteColor.FromBytes(204, 121, 167),
            PaletteColor.FromBytes(0, 114, 178),
            true,
            new[]
            {
                PaletteColor.FromBytes(86, 180, 233),
                PaletteColor.FromBytes(230, 159, 0),
                PaletteColor.FromBytes(0, 114, 178),
                PaletteColor.FromBytes(240, 228, 66),
                PaletteColor.FromBytes(213, 94, 0),
                PaletteColor.FromBytes(204, 121, 167),
            });

        // 3 型色覚では青と黄の軸が潰れ、赤と緑の軸は残るので、味方を青緑・敵を赤にする。強調は敵の赤と明るさの違う桃色にする。
        // 目的の物 (明るい黄緑) と危険 (暗い赤) は明るさで、競合 (淡い赤) と解除済み (暗い緑) は赤と緑の軸と明るさで分ける。

        public static TeamPalette BlueYellow { get; } = new TeamPalette(
            ColorPalette.BlueYellow,
            PaletteColor.FromBytes(40, 200, 180),
            PaletteColor.FromBytes(235, 60, 50),
            _neutral,
            PaletteColor.FromBytes(255, 140, 210),
            PaletteColor.FromBytes(170, 250, 110),
            PaletteColor.FromBytes(220, 30, 30),
            PaletteColor.FromBytes(255, 150, 150),
            PaletteColor.FromBytes(0, 140, 90),
            true,
            new[]
            {
                PaletteColor.FromBytes(40, 200, 180),
                PaletteColor.FromBytes(235, 60, 50),
                PaletteColor.FromBytes(255, 140, 210),
                PaletteColor.FromBytes(0, 140, 90),
                PaletteColor.FromBytes(170, 250, 110),
                PaletteColor.FromBytes(130, 30, 60),
            });

        private static readonly TeamPalette[] _all = { Standard, RedGreen, BlueYellow };

        // ColorVisionMode を添字にした、モードごとの色。null のモードは通常の色 (この組そのもの) を使う。
        private readonly TeamPalette[] _visions;

        public TeamPalette(
            ColorPalette kind,
            PaletteColor friendly,
            PaletteColor enemy,
            PaletteColor neutral,
            PaletteColor highlight,
            PaletteColor objective,
            PaletteColor danger,
            PaletteColor contested,
            PaletteColor safe,
            bool usesMarks,
            IReadOnlyList<PaletteColor> sides = null,
            string friendlyMark = null,
            string enemyMark = null)
        {
            if (!Enum.IsDefined(typeof(ColorPalette), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown color palette");
            }

            friendlyMark = friendlyMark ?? DefaultFriendlyMark;
            enemyMark = enemyMark ?? DefaultEnemyMark;
            if (friendlyMark.Length == 0)
            {
                throw new ArgumentException("the friendly mark must not be empty; turn the marks off with usesMarks instead", nameof(friendlyMark));
            }

            if (enemyMark.Length == 0)
            {
                throw new ArgumentException("the enemy mark must not be empty; turn the marks off with usesMarks instead", nameof(enemyMark));
            }

            // 同じ印では、色だけに頼らず形で敵味方を分けるという印の役目が果たせない。
            if (friendlyMark == enemyMark)
            {
                throw new ArgumentException($"the enemy mark \"{enemyMark}\" is the same as the friendly mark", nameof(enemyMark));
            }

            Kind = kind;
            Friendly = friendly;
            Enemy = enemy;
            Neutral = neutral;
            Highlight = highlight;
            Objective = objective;
            Danger = danger;
            Contested = contested;
            Safe = safe;
            UsesMarks = usesMarks;
            FriendlyMark = friendlyMark;
            EnemyMark = enemyMark;
            Sides = SidesOf(sides, friendly, enemy);
            _visions = new TeamPalette[VisionSlots];
        }

        private TeamPalette(TeamPalette colors, TeamPalette[] visions)
        {
            Kind = colors.Kind;
            Friendly = colors.Friendly;
            Enemy = colors.Enemy;
            Neutral = colors.Neutral;
            Highlight = colors.Highlight;
            Objective = colors.Objective;
            Danger = colors.Danger;
            Contested = colors.Contested;
            Safe = colors.Safe;
            UsesMarks = colors.UsesMarks;
            FriendlyMark = colors.FriendlyMark;
            EnemyMark = colors.EnemyMark;
            Sides = colors.Sides;
            _visions = visions;
        }

        // 静的な欄にしないのは、上の Standard などが静的な初期化で先に作られ、そのときまだ 0 の欄を読むため。
        private static int VisionSlots => Enum.GetValues(typeof(ColorVisionMode)).Length;

        public static IReadOnlyList<TeamPalette> All { get; } = new ReadOnlyCollection<TeamPalette>(_all);

        public ColorPalette Kind { get; }

        public PaletteColor Friendly { get; }

        public PaletteColor Enemy { get; }

        public PaletteColor Neutral { get; }

        public PaletteColor Highlight { get; }

        // 爆弾 (運ばれている・落ちている) と、まだ爆弾の無い設置場所。
        public PaletteColor Objective { get; }

        // 設置された爆弾・爆弾の置かれた設置場所・縮む円の境界。
        public PaletteColor Danger { get; }

        // 両チームが中にいて取り合いになっている拠点。
        public PaletteColor Contested { get; }

        // 解除された爆弾。
        public PaletteColor Safe { get; }

        public bool UsesMarks { get; }

        public string FriendlyMark { get; }

        public string EnemyMark { get; }

        // 3 つ以上の陣営が並ぶ試合 (RTS など) で、陣営の並びの順に使う色。陣営が色より多ければ初めから繰り返す。
        public IReadOnlyList<PaletteColor> Sides { get; }

        public static TeamPalette For(ColorPalette kind)
        {
            switch (kind)
            {
                case ColorPalette.Standard:
                    return Standard;
                case ColorPalette.RedGreen:
                    return RedGreen;
                case ColorPalette.BlueYellow:
                    return BlueYellow;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown color palette");
            }
        }

        // Core は Resources を読めないので、palettes.json で差し替えた組は呼ぶ側 (TeamColors) が読んで渡す。For(kind) は既定の組しか返さない。
        public static TeamPalette For(ColorPalette kind, IReadOnlyList<TeamPalette> palettes)
        {
            if (palettes == null)
            {
                throw new ArgumentNullException(nameof(palettes));
            }

            foreach (var palette in palettes)
            {
                if (palette != null && palette.Kind == kind)
                {
                    return palette;
                }
            }

            if (!Enum.IsDefined(typeof(ColorPalette), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown color palette");
            }

            throw new ArgumentException($"the palettes have no {kind} palette", nameof(palettes));
        }

        public static TeamPalette For(ColorPalette kind, ColorVisionMode vision, IReadOnlyList<TeamPalette> palettes)
        {
            return For(kind, palettes).ForVision(vision);
        }

        // 既定の組がモードごとの色を持たないのは、どう補正するかは見せたい色を決めるゲームのデータ (palettes.json) が決めるため。
        public TeamPalette ForVision(ColorVisionMode vision)
        {
            CheckVision(vision, nameof(vision));
            return _visions[(int)vision] ?? this;
        }

        public bool HasVision(ColorVisionMode vision)
        {
            CheckVision(vision, nameof(vision));
            return _visions[(int)vision] != null;
        }

        public TeamPalette WithVision(ColorVisionMode vision, TeamPalette colors)
        {
            CheckVision(vision, nameof(vision));
            if (vision == ColorVisionMode.None)
            {
                throw new ArgumentException("the colors for no color vision mode are the palette itself", nameof(vision));
            }

            if (colors == null)
            {
                throw new ArgumentNullException(nameof(colors));
            }

            if (colors.Kind != Kind)
            {
                throw new ArgumentException($"the colors are for the {colors.Kind} palette, not {Kind}", nameof(colors));
            }

            // モードの色からさらにモードを引けると、ForVision を重ねたときにどの色になるかが呼び方で変わってしまう。
            foreach (var nested in colors._visions)
            {
                if (nested != null)
                {
                    throw new ArgumentException("the colors for a color vision mode cannot have colors for other modes", nameof(colors));
                }
            }

            var visions = (TeamPalette[])_visions.Clone();
            visions[(int)vision] = colors;
            return new TeamPalette(this, visions);
        }

        // viewer が null (観戦だけで自分のプレイヤーがいないなど) でも 2 チームを見分けられるよう、Alpha を味方・Bravo を敵とみなす。
        public static TeamRelation RelationOf(Team? team, Team? viewer)
        {
            if (!team.HasValue)
            {
                return TeamRelation.Neutral;
            }

            var reference = viewer ?? Team.Alpha;
            return team.Value == reference ? TeamRelation.Friendly : TeamRelation.Enemy;
        }

        public PaletteColor ColorOf(TeamRelation relation)
        {
            switch (relation)
            {
                case TeamRelation.Friendly:
                    return Friendly;
                case TeamRelation.Enemy:
                    return Enemy;
                case TeamRelation.Neutral:
                    return Neutral;
                default:
                    throw new ArgumentOutOfRangeException(nameof(relation), relation, "unknown team relation");
            }
        }

        public PaletteColor ColorOf(Team? team, Team? viewer)
        {
            return ColorOf(RelationOf(team, viewer));
        }

        public PaletteColor SideColor(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must not be negative");
            }

            return Sides[index % Sides.Count];
        }

        public string MarkOf(TeamRelation relation)
        {
            switch (relation)
            {
                case TeamRelation.Friendly:
                    return UsesMarks ? FriendlyMark : string.Empty;
                case TeamRelation.Enemy:
                    return UsesMarks ? EnemyMark : string.Empty;
                case TeamRelation.Neutral:
                    return string.Empty;
                default:
                    throw new ArgumentOutOfRangeException(nameof(relation), relation, "unknown team relation");
            }
        }

        public string NameplateText(TeamRelation relation, string name)
        {
            var mark = MarkOf(relation);
            name = name ?? string.Empty;
            return mark.Length > 0 ? mark + " " + name : name;
        }

        public override string ToString()
        {
            return Kind.ToString();
        }

        // 並びを渡さない組でも、2 つの陣営は敵味方の色で見分けられるようにする。
        private static ReadOnlyCollection<PaletteColor> SidesOf(IReadOnlyList<PaletteColor> sides, PaletteColor friendly, PaletteColor enemy)
        {
            if (sides == null)
            {
                return new ReadOnlyCollection<PaletteColor>(new[] { friendly, enemy });
            }

            if (sides.Count == 0)
            {
                throw new ArgumentException("sides must have at least one color", nameof(sides));
            }

            var copy = new PaletteColor[sides.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = sides[i];
            }

            return new ReadOnlyCollection<PaletteColor>(copy);
        }

        private static void CheckVision(ColorVisionMode vision, string name)
        {
            if (!Enum.IsDefined(typeof(ColorVisionMode), vision))
            {
                throw new ArgumentOutOfRangeException(name, vision, "unknown color vision mode");
            }
        }
    }
}
