using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core.Net
{
    // Projectile は id を持たないので、送る側で撃たれてから消えるまで同じ id を振る。差分の基準と同じ弾を見分け、受け手が補間するため。
    public sealed class ShotIds
    {
        private readonly Dictionary<Projectile, int> _ids = new Dictionary<Projectile, int>();
        private readonly HashSet<Projectile> _seen = new HashSet<Projectile>();
        private readonly List<Projectile> _gone = new List<Projectile>();
        private int _next;

        public int Count => _ids.Count;

        // 一覧に無くなった弾の id を忘れ、新しい弾に次の id を振る。
        public void Update(IReadOnlyList<Projectile> shots)
        {
            if (shots == null)
            {
                throw new ArgumentNullException(nameof(shots));
            }

            _seen.Clear();
            for (var i = 0; i < shots.Count; i++)
            {
                var shot = shots[i];
                _seen.Add(shot);
                if (!_ids.ContainsKey(shot))
                {
                    _ids.Add(shot, _next);

                    // スナップショットは負の id を断るので、一周したら 0 へ戻す。それほど長く残る弾は無い。
                    _next = _next == int.MaxValue ? 0 : _next + 1;
                }
            }

            _gone.Clear();
            foreach (var shot in _ids.Keys)
            {
                if (!_seen.Contains(shot))
                {
                    _gone.Add(shot);
                }
            }

            foreach (var shot in _gone)
            {
                _ids.Remove(shot);
            }
        }

        public int IdOf(Projectile shot)
        {
            if (shot == null)
            {
                throw new ArgumentNullException(nameof(shot));
            }

            if (!_ids.TryGetValue(shot, out var id))
            {
                throw new ArgumentException("the shot has no id; call Update with the shots first", nameof(shot));
            }

            return id;
        }

        public void Clear()
        {
            _ids.Clear();
            _next = 0;
        }
    }
}
