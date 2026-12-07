using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // カットの JSON (CutsceneJson) は目印の Id だけを書き、置き場所を持たないので、サンプルのシーンビルダーが置く場所をこちらに書く。
    public sealed class MinimalCutsceneAnchor
    {
        public MinimalCutsceneAnchor(string id, Vector3 position)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (!IsFinite(position.X) || !IsFinite(position.Y) || !IsFinite(position.Z))
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, nameof(position) + " must be finite");
            }

            Position = position;
        }

        public string Id { get; }

        // 向きを持たないのは、サンプルのショットはどれも lookAtAnchorId で向きを決めるため。
        public Vector3 Position { get; }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    public sealed class MinimalCutsceneAnchors
    {
        public static MinimalCutsceneAnchors Empty { get; } = new MinimalCutsceneAnchors(Array.Empty<MinimalCutsceneAnchor>());

        public MinimalCutsceneAnchors(IReadOnlyList<MinimalCutsceneAnchor> anchors)
        {
            if (anchors == null)
            {
                throw new ArgumentNullException(nameof(anchors));
            }

            Anchors = SpecLists.UniqueById(anchors, a => a.Id, nameof(anchors));
        }

        public IReadOnlyList<MinimalCutsceneAnchor> Anchors { get; }

        public MinimalCutsceneAnchor Find(string id)
        {
            return SpecLists.FindById(Anchors, a => a.Id, id);
        }

        public static IReadOnlyList<string> IdsUsedBy(CutsceneSpec cutscene)
        {
            if (cutscene == null)
            {
                throw new ArgumentNullException(nameof(cutscene));
            }

            var ids = new List<string>();
            Collect(cutscene, ids, new HashSet<string>(StringComparer.Ordinal));
            return ids;
        }

        // 同じ目印を使うカットが並んでも、1 つの目印は 1 度だけ置く。
        public static IReadOnlyList<string> IdsUsedBy(CutsceneCatalog cutscenes)
        {
            if (cutscenes == null)
            {
                throw new ArgumentNullException(nameof(cutscenes));
            }

            var ids = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cutscene in cutscenes.Cutscenes)
            {
                Collect(cutscene, ids, seen);
            }

            return ids;
        }

        private static void Collect(CutsceneSpec cutscene, List<string> ids, HashSet<string> seen)
        {
            foreach (var shot in cutscene.Shots)
            {
                if (seen.Add(shot.FromAnchorId))
                {
                    ids.Add(shot.FromAnchorId);
                }

                if (shot.LooksAtAnchor && seen.Add(shot.LookAtAnchorId))
                {
                    ids.Add(shot.LookAtAnchorId);
                }
            }
        }
    }

    public static class MinimalCutsceneAnchorsJson
    {
        public const string AnchorsItem = "anchors";
        public const string IdItem = "id";
        public const string PositionItem = "position";

        private const string _kind = "minimal cutscene anchors JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { AnchorsItem };

        // 項目名は MinimalCutsceneAnchor の引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> AnchorItemNames { get; } = new[] { IdItem, PositionItem };

        public static MinimalCutsceneAnchors Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                fields.Require(AnchorsItem);
                var anchors = SpecJsonReader.ReadList(fields, AnchorsItem, AnchorItemNames, ReadAnchor);
                return SpecJsonReader.Build(fields, ItemNames, () => new MinimalCutsceneAnchors(anchors));
            });
        }

        private static MinimalCutsceneAnchor ReadAnchor(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var position = entry.ReadVector3(PositionItem);
            return new MinimalCutsceneAnchor(id, position);
        }
    }
}
