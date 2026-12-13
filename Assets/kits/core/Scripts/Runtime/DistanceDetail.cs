using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 子に置いた詳細度ごとの見た目 (段 0 が最も細かい) の Renderer を、距離で決めた段に合わせて出し入れし、描かない距離では全部の Renderer を切る。
    // 見た目の段が空なら段を 1 つとして扱い、描かない距離だけを効かせる。距離を調べる順番と回数は DistanceDetails が受け持つ。
    // GameObject ごと隠さず Renderer を切るのは、見えない間も子の動き (体力バーの伸び縮みなど) と、持ち主が付けた表示の切り替えを止めないため。
    public sealed class DistanceDetail : MonoBehaviour
    {
        [SerializeField, Tooltip("詳細度ごとの見た目の根 (近い順)。空なら段を 1 つとして扱い、描かない距離だけを効かせる")]
        private List<AssetOverride<GameObject>> _levels = new List<AssetOverride<GameObject>>();

        private readonly List<Renderer> _hidden = new List<Renderer>();
        private readonly List<Renderer> _found = new List<Renderer>();
        private Renderer[][] _levelRenderers;
        private DetailStep _step = DetailStep.Unknown;

        public DetailStep Step => _step;

        // 子に置いた見た目の段の数。見た目の段が空なら 1。
        public int LevelCount => Math.Max(1, CollectLevels().Length);

        public IReadOnlyList<GameObject> Levels
        {
            get
            {
                var levels = new List<GameObject>(_levels.Count);
                foreach (var level in _levels)
                {
                    if (level.IsSet)
                    {
                        levels.Add(level.Asset);
                    }
                }

                return levels;
            }
        }

        // コードで組む見た目に段を渡し、最も細かい段だけを見せる。替えたら前に決めた段を捨て、次の Apply で決め直す。
        public void SetLevels(IEnumerable<GameObject> levels)
        {
            _ = levels ?? throw new ArgumentNullException(nameof(levels));
            Reveal();
            _levels.Clear();
            foreach (var level in levels)
            {
                if (level != null)
                {
                    _levels.Add(level);
                }
            }

            _levelRenderers = null;
            _step = DetailStep.Unknown;
            ShowLevel(0);
        }

        // viewer からの距離で次の段を決めて見せ、決めた段を返す。
        public DetailStep Apply(DetailSpec spec, Vector3 viewer)
        {
            _ = spec ?? throw new ArgumentNullException(nameof(spec));
            var next = DetailLevels.Next(spec, Vector3.Distance(viewer, transform.position), _step);
            Show(next);
            return next;
        }

        // 調整値の段の数が見た目の段より多いときは、見た目の最も粗い段で見せる。
        public void Show(DetailStep step)
        {
            if (!step.Known)
            {
                throw new ArgumentException("an unknown step cannot be shown", nameof(step));
            }

            if (step == _step)
            {
                return;
            }

            if (!step.Visible)
            {
                Hide();
            }
            else
            {
                Reveal();
                ShowLevel(step.Level);
            }

            _step = step;
        }

        // 距離を 1 度も調べないうち (距離で変わらない調整値のときも) に全部の段が重なって描かれないよう、最も細かい段だけを見せておく。
        private void Awake()
        {
            if (!_step.Known)
            {
                ShowLevel(0);
            }
        }

        private Renderer[][] CollectLevels()
        {
            if (_levelRenderers != null)
            {
                return _levelRenderers;
            }

            var groups = new List<Renderer[]>(_levels.Count);
            foreach (var level in _levels)
            {
                if (level.IsSet)
                {
                    groups.Add(level.Asset.GetComponentsInChildren<Renderer>(true));
                }
            }

            _levelRenderers = groups.ToArray();
            return _levelRenderers;
        }

        private void ShowLevel(int level)
        {
            var groups = CollectLevels();
            if (groups.Length == 0)
            {
                return;
            }

            var shown = Math.Min(level, groups.Length - 1);
            for (var i = 0; i < groups.Length; i++)
            {
                if (i != shown)
                {
                    SetEnabled(groups[i], false);
                }
            }

            // 段どうしが同じ Renderer を分け合っていても見せる段の物が消えないよう、見せる段は最後に入れる。
            SetEnabled(groups[shown], true);
        }

        // 消す時点の子を集めるのは、作った後に足された子 (選択の輪など) も一緒に切るため。点いていた物だけを覚え、戻すときにそれだけを点け直す。
        private void Hide()
        {
            if (_step.Known && !_step.Visible)
            {
                return;
            }

            _found.Clear();
            GetComponentsInChildren(true, _found);
            foreach (var renderer in _found)
            {
                if (renderer.enabled)
                {
                    renderer.enabled = false;
                    _hidden.Add(renderer);
                }
            }

            _found.Clear();
        }

        private void Reveal()
        {
            foreach (var renderer in _hidden)
            {
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }

            _hidden.Clear();
        }

        private static void SetEnabled(Renderer[] renderers, bool enabled)
        {
            foreach (var renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = enabled;
                }
            }
        }
    }
}
