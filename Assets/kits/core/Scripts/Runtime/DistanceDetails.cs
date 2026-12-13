using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 盤に並ぶ DistanceDetail を持ち、1 回の Step で DetailSpec.ChecksPerFrame 個までの距離を調べて段を替える。
    // 消された DistanceDetail は回ってきたときに一覧から外すので、持ち主が外し忘れても残らない。
    public sealed class DistanceDetails
    {
        private readonly List<DistanceDetail> _items = new List<DistanceDetail>();
        private readonly DetailSweep _sweep = new DetailSweep();
        private readonly Func<DistanceDetail, bool> _visit;
        private Vector3 _viewer;

        public DistanceDetails(DetailSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _visit = Visit;
        }

        public DetailSpec Spec { get; }

        public int Count => _items.Count;

        public IReadOnlyList<DistanceDetail> Items => _items;

        public void Add(DistanceDetail detail)
        {
            if (detail == null)
            {
                throw new ArgumentNullException(nameof(detail));
            }

            _items.Add(detail);
        }

        // 見る位置 (カメラ) からの距離で、前の回の続きから上限の数だけ段を決め直し、調べた数を返す。
        // 距離で変わる物の無い調整値 (段が 1 つで描かない距離も無い) なら、何も触らずに 0 を返して今の見え方を保つ。
        public int Step(Vector3 viewer)
        {
            if (!Spec.ChangesWithDistance)
            {
                return 0;
            }

            _viewer = viewer;
            return _sweep.Step(_items, Spec.ChecksPerFrame, _visit);
        }

        public void Clear()
        {
            _items.Clear();
            _sweep.Reset();
        }

        private bool Visit(DistanceDetail detail)
        {
            // 親ごと消えた物は Unity の == で null になるので、ここで外す。
            if (detail == null)
            {
                return false;
            }

            detail.Apply(Spec, _viewer);
            return true;
        }
    }
}
