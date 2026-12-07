using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // 進行の側の物 (敵・弾・ユニットなど) の鍵ごとに、それを写す見た目を持つ。見た目の側は毎回の写しで出てきた鍵を Keep か Add で印し、
    // 最後に RemoveUnkept を呼ぶと、印の付かなかった鍵の GameObject を消して一覧から外す。消えた物の見た目が画面に残らないようにするため。
    public sealed class ViewTable<TKey, TView>
        where TView : class
    {
        private readonly Dictionary<TKey, TView> _views;
        private readonly HashSet<TKey> _kept;
        private readonly List<TKey> _gone = new List<TKey>();
        private readonly Func<TView, GameObject> _objectOf;

        // objectOf は見た目から消す GameObject を引く。null を返したものは一覧から外すだけにする。
        public ViewTable(Func<TView, GameObject> objectOf, IEqualityComparer<TKey> comparer = null)
        {
            _objectOf = objectOf ?? throw new ArgumentNullException(nameof(objectOf));
            _views = new Dictionary<TKey, TView>(comparer ?? EqualityComparer<TKey>.Default);
            _kept = new HashSet<TKey>(comparer ?? EqualityComparer<TKey>.Default);
        }

        public int Count => _views.Count;

        public IEnumerable<TKey> Keys => _views.Keys;

        public IEnumerable<TView> Views => _views.Values;

        public bool Contains(TKey key)
        {
            return _views.ContainsKey(key);
        }

        // 印を付けずに引く。写しの外 (テストや選択の輪の付け先など) から見た目を探すときに使う。
        public bool TryGet(TKey key, out TView view)
        {
            return _views.TryGetValue(key, out view);
        }

        // 持っていれば印を付けて返す。無ければ false で、呼び手が作って Add する。
        public bool TryKeep(TKey key, out TView view)
        {
            if (!_views.TryGetValue(key, out view))
            {
                return false;
            }

            _kept.Add(key);
            return true;
        }

        // 新しく作った見た目を入れ、印を付ける。同じ鍵が既にあれば、前の見た目を置き去りにしないよう断る。
        public void Add(TKey key, TView view)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            _views.Add(key, view);
            _kept.Add(key);
        }

        // 前の RemoveUnkept から印の付かなかった鍵の見た目を消し、消した数を返す。印は次の写しのために外す。
        public int RemoveUnkept()
        {
            // 印は一覧にある鍵にしか付かないので、数が同じなら消えた物は無い。毎フレーム外す鍵を探さずに済ませる。
            if (_kept.Count == _views.Count)
            {
                _kept.Clear();
                return 0;
            }

            _gone.Clear();
            foreach (var key in _views.Keys)
            {
                if (!_kept.Contains(key))
                {
                    _gone.Add(key);
                }
            }

            foreach (var key in _gone)
            {
                Destroy(_views[key]);
                _views.Remove(key);
            }

            _kept.Clear();
            return _gone.Count;
        }

        // 1 つだけ消す。持っていなければ false。
        public bool Remove(TKey key)
        {
            if (!_views.TryGetValue(key, out var view))
            {
                return false;
            }

            Destroy(view);
            _views.Remove(key);
            _kept.Remove(key);
            return true;
        }

        // やり直しで前の遊びの見た目をすべて消す。
        public void Clear()
        {
            foreach (var view in _views.Values)
            {
                Destroy(view);
            }

            _views.Clear();
            _kept.Clear();
        }

        private void Destroy(TView view)
        {
            // 親ごと先に消えた見た目は、Unity の == で null になる。その GameObject を引くと MissingReferenceException になるので飛ばす。
            if (view is UnityEngine.Object unityObject && unityObject == null)
            {
                return;
            }

            UnityObjects.DestroySafely(_objectOf(view));
        }
    }
}
