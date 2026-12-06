using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Arena.Core
{
    // どの id がパーツの一覧にあるかは知らず、読み込み (OwnedPartsJson) と組み替え (LoadoutEditor) が一覧と照らす。一覧を持たせないのは、ゲームが parts.json を差し替えても、所持の型を作り直さずに済ませるため。
    public sealed class OwnedParts
    {
        private readonly HashSet<string> _ids = new HashSet<string>(StringComparer.Ordinal);

        public static readonly OwnedParts Starter = new OwnedParts(
            new[]
            {
                PartCatalog.SturdyFrameId,
                PartCatalog.NimbleFrameId,
                PartCatalog.SpringLegsId,
                PartCatalog.NeedleGunId,
                PartCatalog.LobBombId,
                PartCatalog.DrifterPodId,
            },
            new Loadout(PartCatalog.SturdyFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId));

        // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
        public OwnedParts(IEnumerable<string> parts, Loadout loadout)
        {
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            var list = new List<string>();
            foreach (var part in parts)
            {
                var id = SpecGuard.ReferenceId(part);
                if (id.Length == 0)
                {
                    throw new ArgumentException("parts must not contain an empty id", nameof(parts));
                }

                if (!_ids.Add(id))
                {
                    throw new ArgumentException("part id '" + id + "' is owned more than once", nameof(parts));
                }

                list.Add(id);
            }

            PartIds = new ReadOnlyCollection<string>(list);
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));

            // 空のスロットも断るのは、組み替えの途中の組は LoadoutEditor が持ち、ここには保存して試合へ出せる組だけを置くため。
            foreach (var slot in PartSlots.All)
            {
                var id = loadout.IdOf(slot);
                if (id.Length == 0)
                {
                    throw new LoadoutException(slot, id, "the " + PartSlots.NameOf(slot) + " slot has no part");
                }

                if (!_ids.Contains(id))
                {
                    throw new LoadoutException(slot, id, "part '" + id + "' in the " + PartSlots.NameOf(slot) + " slot is not owned");
                }
            }
        }

        public IReadOnlyList<string> PartIds { get; }

        public Loadout Loadout { get; }

        public bool Owns(string id)
        {
            return id != null && _ids.Contains(SpecGuard.ReferenceId(id));
        }

        // 持っていないパーツを組んだ Loadout は LoadoutException で断る。
        public OwnedParts WithLoadout(Loadout loadout)
        {
            return new OwnedParts(PartIds, loadout);
        }

        // 持っているパーツを足しても同じ所持を返す。手に入れる処理が、すでに持っているかを先に調べずに済むようにするため。
        public OwnedParts WithPart(string id)
        {
            if (Owns(id))
            {
                return this;
            }

            var ids = new List<string>(PartIds) { id };
            return new OwnedParts(ids, Loadout);
        }

        // 一覧の並びで返すのは、手に入れた順でなく、どの所持でも同じ順に替わるようにするため。一覧に無い id は飛ばす。
        public IReadOnlyList<PartSpec> InSlot(PartSlot slot, PartCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var found = new List<PartSpec>();
            foreach (var part in catalog.InSlot(slot))
            {
                if (_ids.Contains(part.Id))
                {
                    found.Add(part);
                }
            }

            return found;
        }
    }
}
