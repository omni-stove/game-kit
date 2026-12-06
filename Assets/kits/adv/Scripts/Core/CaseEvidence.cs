using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 証拠品は同じものを 2 つ持たないので、数でなく持っているかどうかだけを覚える。
    // スクリプトの授受の命令がそのまま証拠品を渡し受けできるよう、IStoryItems を兼ねる。
    public sealed class CaseEvidence : IStoryItems
    {
        private readonly List<string> _ids = new List<string>();
        private readonly HashSet<string> _held = new HashSet<string>(StringComparer.Ordinal);

        public CaseEvidence(CaseCatalog catalog)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public event Action<string> Added;

        public event Action<string> Removed;

        public CaseCatalog Catalog { get; }

        // 手に入れた順。証拠品の一覧をこの順に並べられるよう、集合でなく並びで持つ。
        public IReadOnlyList<string> Ids => _ids.AsReadOnly();

        public int Count => _ids.Count;

        public bool Has(string evidenceId)
        {
            return evidenceId != null && _held.Contains(evidenceId);
        }

        // 初めて手に入れたときだけ true を返す。
        public bool Add(string evidenceId)
        {
            var id = Known(evidenceId, nameof(evidenceId));
            if (!_held.Add(id))
            {
                return false;
            }

            _ids.Add(id);
            Added?.Invoke(id);
            return true;
        }

        public bool Remove(string evidenceId)
        {
            var id = Known(evidenceId, nameof(evidenceId));
            if (!_held.Remove(id))
            {
                return false;
            }

            _ids.Remove(id);
            Removed?.Invoke(id);
            return true;
        }

        // 保存から戻すときは手に入れた演出を出し直さないよう、Added を知らせずに置き換える。
        public void Restore(IReadOnlyList<string> evidenceIds)
        {
            var ids = Checked(evidenceIds, nameof(evidenceIds));
            _ids.Clear();
            _held.Clear();
            foreach (var id in ids)
            {
                _ids.Add(id);
                _held.Add(id);
            }
        }

        // Restore が途中で断って持ち物を半端に変えないよう、置き換える前に確かめる口を分ける。
        public List<string> Checked(IReadOnlyList<string> evidenceIds, string paramName)
        {
            if (evidenceIds == null)
            {
                throw new ArgumentNullException(paramName);
            }

            var ids = new List<string>(evidenceIds.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var evidenceId in evidenceIds)
            {
                var id = Known(evidenceId, paramName);
                if (!seen.Add(id))
                {
                    throw new ArgumentException(paramName + " contains the evidence '" + id + "' twice", paramName);
                }

                ids.Add(id);
            }

            return ids;
        }

        int IStoryItems.CountOf(string itemId)
        {
            return Has(itemId) ? 1 : 0;
        }

        int IStoryItems.RoomFor(string itemId)
        {
            return Catalog.HasEvidence(itemId) && !Has(itemId) ? 1 : 0;
        }

        int IStoryItems.Add(string itemId, int count)
        {
            return count > 0 && Add(itemId) ? 1 : 0;
        }

        int IStoryItems.Remove(string itemId, int count)
        {
            return count > 0 && Remove(itemId) ? 1 : 0;
        }

        private string Known(string evidenceId, string paramName)
        {
            var id = SpecLists.Id(evidenceId, paramName);
            if (!Catalog.HasEvidence(id))
            {
                throw new ArgumentException("'" + id + "' is not one of the evidence", paramName);
            }

            return id;
        }
    }
}
