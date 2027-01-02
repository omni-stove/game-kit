using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 付けた RectTransform をセーフエリアの内側に合わせる。親は画面いっぱいの RectTransform (Canvas の直下) に置く。
    // 画面の回転や解像度の変化はイベントで届かない機種があるので、毎フレーム読んで変わったときだけ合わせ直す。
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("GameKit/Safe Area Fitter")]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private bool _fitted;

        // 合わせ直した。
        public event Action<ScreenSafeArea> Fitted;

        // null なら SafeAreaScreen.Current を読む。
        public Func<ScreenSafeArea> Source { get; set; }

        // 最後に合わせたセーフエリア。
        public ScreenSafeArea Applied { get; private set; }

        public bool HasFitted => _fitted;

        private RectTransform Rect => _rect != null ? _rect : _rect = (RectTransform)transform;

        // 前に合わせたときから変わっていれば合わせ直し、合わせ直したら true を返す。
        public bool Refresh()
        {
            var area = Source != null ? Source() : SafeAreaScreen.Current;
            if (_fitted && area == Applied)
            {
                return false;
            }

            Apply(area);
            return true;
        }

        public void Apply(ScreenSafeArea area)
        {
            var rect = Rect;
            rect.anchorMin = new Vector2(area.AnchorMinX, area.AnchorMinY);
            rect.anchorMax = new Vector2(area.AnchorMaxX, area.AnchorMaxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Applied = area;
            _fitted = true;
            Fitted?.Invoke(area);
        }

        private void OnEnable()
        {
            _fitted = false;
            Refresh();
        }

        private void Update()
        {
            Refresh();
        }
    }
}
