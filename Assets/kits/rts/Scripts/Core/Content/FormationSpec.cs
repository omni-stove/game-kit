using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Rts.Core
{
    public enum FormationShape
    {
        // 横列。横に並び、width を超えた分は後ろの列に回る。
        Line,

        // 縦列。width の数の列で前後に並ぶ。
        Column,

        // まとまり。正方に近く並べ、列ごとに半分ずらす。
        Cluster,
    }

    // 移動の命令で組が着く並び。命令の typeId に Id を書いて選ぶ。
    public sealed class FormationSpec
    {
        public const string LineId = "line";
        public const string ColumnId = "column";
        public const string ClusterId = "cluster";

        public const float DefaultSpacing = 1f;
        public const int DefaultWidth = 0;

        // JSON の shape に書く名前。FormationShape の並びにそろえる。
        public static readonly IReadOnlyList<string> ShapeNames = Array.AsReadOnly(new[] { "line", "column", "cluster" });

        public FormationSpec(string id, string nameKey = null, FormationShape shape = FormationShape.Cluster, float spacing = DefaultSpacing, int width = DefaultWidth)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            Shape = SpecGuard.Defined(shape, nameof(shape));
            Spacing = SpecGuard.PositiveFinite(spacing, nameof(spacing));
            Width = SpecGuard.NonNegative(width, nameof(width));
        }

        public static IdTable<FormationSpec> Defaults { get; } = Create(new[]
        {
            new FormationSpec(LineId, "rts.formation.line", FormationShape.Line, 1f, 8),
            new FormationSpec(ColumnId, "rts.formation.column", FormationShape.Column, 1f, 1),
            new FormationSpec(ClusterId, "rts.formation.cluster", FormationShape.Cluster, 1f, 0),
        });

        public string Id { get; }

        public string NameKey { get; }

        public FormationShape Shape { get; }

        // 隣の場所との間のマスの数。
        public float Spacing { get; }

        // 1 列に並ぶ数。0 なら形が決める (横列は全員、縦列は 1、まとまりは数の平方根)。
        public int Width { get; }

        public static IdTable<FormationSpec> Create(IReadOnlyList<FormationSpec> formations)
        {
            return new IdTable<FormationSpec>(formations, formation => formation.Id, MovementJson.FormationsItem, false);
        }

        public int FilesFor(int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            int width;
            if (Width > 0)
            {
                width = Width;
            }
            else if (Shape == FormationShape.Line)
            {
                width = count;
            }
            else if (Shape == FormationShape.Column)
            {
                width = 1;
            }
            else
            {
                width = (int)Math.Ceiling(Math.Sqrt(count));
            }

            return Math.Min(width, count);
        }

        // count の数の場所を、組の中心を原点に置いて返す。X は進む向きに対して横、Y は前で、先頭の列から左から順に並べる。
        public IReadOnlyList<Vector2> Layout(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "count must not be negative");
            }

            var places = new Vector2[count];
            if (count == 0)
            {
                return places;
            }

            var files = FilesFor(count);
            var ranks = (count + files - 1) / files;
            var index = 0;
            for (var rank = 0; rank < ranks; rank++)
            {
                var inRank = Math.Min(files, count - index);
                var forward = (((ranks - 1) * 0.5f) - rank) * Spacing;

                // まとまりは列ごとに逆へ 4 分の 1 ずらし、前後の列の間を半分ずらす。前後の隣との間は間隔より狭くならない。
                var stagger = Shape == FormationShape.Cluster && ranks > 1 ? ((rank % 2 == 0) ? -0.25f : 0.25f) * Spacing : 0f;
                for (var file = 0; file < inRank; file++)
                {
                    places[index++] = new Vector2(((file - ((inRank - 1) * 0.5f)) * Spacing) + stagger, forward);
                }
            }

            return places;
        }
    }
}
