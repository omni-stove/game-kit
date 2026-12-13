using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "NoiseSetting", menuName = "Game Kit/Noise Setting")]
    public sealed class NoiseSetting : ScriptableObject
    {
        public const string LogTag = "[Noise]";

        [SerializeField, Tooltip("ノイズの組み合わせの JSON (NoiseJson)。空なら既定の OpenSimplex2 を 1 つ使う")]
        private TextAsset _spec;

        [Header("プレビュー")]
        [SerializeField, Min(1), Tooltip("焼く PNG の幅 (画素)")]
        private int _previewWidth = NoisePreviewArea.DefaultSize;

        [SerializeField, Min(1), Tooltip("焼く PNG の高さ (画素)")]
        private int _previewHeight = NoisePreviewArea.DefaultSize;

        [SerializeField, Tooltip("左下の画素で引く座標")]
        private Vector2 _previewOrigin = Vector2.zero;

        [SerializeField, Min(0.0001f), Tooltip("1 画素ぶんの座標の幅")]
        private float _previewUnitsPerPixel = NoisePreviewArea.DefaultUnitsPerPixel;

        [SerializeField, Tooltip("オンなら 3 次元のノイズを z = 奥行きの面で切って焼く")]
        private bool _previewSlice3D;

        [SerializeField, Tooltip("3 次元で焼くときの z")]
        private float _previewDepth;

        [SerializeField, Tooltip("黒と白にするノイズの値 (x が黒、y が白)")]
        private Vector2 _previewRange = new Vector2(NoisePreviewArea.DefaultLow, NoisePreviewArea.DefaultHigh);

        private NoiseSpec _cached;

        public TextAsset SpecJson
        {
            get => _spec;
            set
            {
                _spec = value;
                _cached = null;
            }
        }

        // 読めない JSON は Console に出して既定の組み合わせで続ける。焼く処理のように誤りで止めたいときは ReadSpec を使う。
        public NoiseSpec Spec => _cached ?? (_cached = TuningAssets.ReadOr(
            _spec != null ? _spec.text : null,
            _spec != null ? _spec.name : name,
            NoiseJson.Parse,
            NoiseSpec.Default,
            message => Debug.LogError(ContentLog.SourceRejected(LogTag, message), this)));

        public int PreviewWidth
        {
            get => _previewWidth;
            set => _previewWidth = value;
        }

        public int PreviewHeight
        {
            get => _previewHeight;
            set => _previewHeight = value;
        }

        public Vector2 PreviewOrigin
        {
            get => _previewOrigin;
            set => _previewOrigin = value;
        }

        public float PreviewUnitsPerPixel
        {
            get => _previewUnitsPerPixel;
            set => _previewUnitsPerPixel = value;
        }

        public bool PreviewSlice3D
        {
            get => _previewSlice3D;
            set => _previewSlice3D = value;
        }

        public float PreviewDepth
        {
            get => _previewDepth;
            set => _previewDepth = value;
        }

        public Vector2 PreviewRange
        {
            get => _previewRange;
            set => _previewRange = value;
        }

        public NoisePreviewArea PreviewArea => new NoisePreviewArea(
            _previewWidth,
            _previewHeight,
            _previewOrigin.x,
            _previewOrigin.y,
            _previewUnitsPerPixel,
            _previewSlice3D,
            _previewDepth,
            _previewRange.x,
            _previewRange.y);

        public NoiseSpec ReadSpec()
        {
            return _spec == null ? NoiseSpec.Default : NoiseJson.Parse(_spec.text, _spec.name);
        }

        public NoiseField CreateField()
        {
            return new NoiseField(Spec);
        }

        // インスペクターで JSON を差し替えたら、次に引くときに読み直す。
        private void OnValidate()
        {
            _cached = null;
        }
    }
}
