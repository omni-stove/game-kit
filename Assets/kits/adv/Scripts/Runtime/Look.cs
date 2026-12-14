using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    // 背景は中心、立ち絵は足元、証拠品のアイコンは中心を原点にした Sprite で受ける。空ならどれも GameKit.Runtime の StandInShapes で仮の形を作る。
    // 大きさと時間は Inspector で替えられるよう、ここに既定値ごと持つ。
    [Serializable]
    public sealed class Look
    {
        public const float DefaultViewHeight = 10f;
        public const float DefaultPortraitHeight = 7f;
        public const float DefaultPortraitSlide = 1.5f;
        public const float DefaultPortraitEnterSeconds = 0.25f;
        public const float DefaultPortraitExitSeconds = 0.2f;
        public const float DefaultEvidenceIconSize = 1.5f;
        public const float DefaultEvidenceShowSeconds = 1.5f;

        [SerializeField, Tooltip("場所ごとの背景 (Places) に Id の無い場所に使う")]
        private AssetOverride<Sprite> _background;

        [SerializeField]
        private List<LookEntry<Sprite>> _places = new List<LookEntry<Sprite>>();

        [SerializeField]
        private List<ExpressionLookEntry<Sprite>> _portraits = new List<ExpressionLookEntry<Sprite>>();

        [SerializeField]
        private List<LookEntry<Sprite>> _evidence = new List<LookEntry<Sprite>>();

        [SerializeField, Tooltip("仮の形に使う材質。空なら今の描画の仕組みに合う物を作る")]
        private AssetOverride<Material> _material;

        [SerializeField, Tooltip("カメラに映す縦の広さ (ワールドの単位)。背景はこの高さに合わせて伸ばす")]
        private float _viewHeight = DefaultViewHeight;

        [SerializeField, Tooltip("立ち絵の高さ (ワールドの単位)")]
        private float _portraitHeight = DefaultPortraitHeight;

        [SerializeField, Tooltip("立ち絵が出入りするときに横へ動く幅 (ワールドの単位)")]
        private float _portraitSlide = DefaultPortraitSlide;

        [SerializeField, Tooltip("立ち絵が出てくるのにかける秒。0 ならすぐに出る")]
        private float _portraitEnterSeconds = DefaultPortraitEnterSeconds;

        [SerializeField, Tooltip("立ち絵が下がるのにかける秒。0 ならすぐに消える")]
        private float _portraitExitSeconds = DefaultPortraitExitSeconds;

        [SerializeField, Tooltip("手に入れた証拠品のアイコンの一辺 (ワールドの単位)")]
        private float _evidenceIconSize = DefaultEvidenceIconSize;

        [SerializeField, Tooltip("手に入れた証拠品のアイコンを出しておく秒")]
        private float _evidenceShowSeconds = DefaultEvidenceShowSeconds;

        public Look()
        {
        }

        public Look(
            Sprite background = null,
            IEnumerable<LookEntry<Sprite>> places = null,
            IEnumerable<ExpressionLookEntry<Sprite>> portraits = null,
            IEnumerable<LookEntry<Sprite>> evidence = null,
            Material material = null,
            float viewHeight = DefaultViewHeight,
            float portraitHeight = DefaultPortraitHeight,
            float portraitSlide = DefaultPortraitSlide,
            float portraitEnterSeconds = DefaultPortraitEnterSeconds,
            float portraitExitSeconds = DefaultPortraitExitSeconds,
            float evidenceIconSize = DefaultEvidenceIconSize,
            float evidenceShowSeconds = DefaultEvidenceShowSeconds)
        {
            _background = background;
            _places = new List<LookEntry<Sprite>>(places ?? Array.Empty<LookEntry<Sprite>>());
            _portraits = new List<ExpressionLookEntry<Sprite>>(portraits ?? Array.Empty<ExpressionLookEntry<Sprite>>());
            _evidence = new List<LookEntry<Sprite>>(evidence ?? Array.Empty<LookEntry<Sprite>>());
            _material = material;
            _viewHeight = viewHeight;
            _portraitHeight = portraitHeight;
            _portraitSlide = portraitSlide;
            _portraitEnterSeconds = portraitEnterSeconds;
            _portraitExitSeconds = portraitExitSeconds;
            _evidenceIconSize = evidenceIconSize;
            _evidenceShowSeconds = evidenceShowSeconds;
        }

        public AssetOverride<Sprite> Background => _background;

        public IReadOnlyList<LookEntry<Sprite>> Places => _places;

        public IReadOnlyList<ExpressionLookEntry<Sprite>> Portraits => _portraits;

        public IReadOnlyList<LookEntry<Sprite>> Evidence => _evidence;

        public AssetOverride<Material> Material => _material;

        // Inspector で 0 や負の値、数でない値を入れても形が潰れたり裏返ったりしないよう、読むときに既定値か 0 へ戻す。
        public float ViewHeight => Positive(_viewHeight, DefaultViewHeight);

        public float PortraitHeight => Positive(_portraitHeight, DefaultPortraitHeight);

        public float PortraitSlide => NonNegative(_portraitSlide);

        public float PortraitEnterSeconds => NonNegative(_portraitEnterSeconds);

        public float PortraitExitSeconds => NonNegative(_portraitExitSeconds);

        public float EvidenceIconSize => Positive(_evidenceIconSize, DefaultEvidenceIconSize);

        public float EvidenceShowSeconds => NonNegative(_evidenceShowSeconds);

        // 空なら仮の形を作る。
        public Sprite BackgroundSprite(string placeId)
        {
            return LookEntries.Find(_places, placeId) ?? _background.Asset;
        }

        public Sprite PortraitSprite(string characterId, string expressionId)
        {
            return LookEntries.Find(_portraits, characterId, expressionId);
        }

        public Sprite EvidenceSprite(string evidenceId)
        {
            return LookEntries.Find(_evidence, evidenceId);
        }

        private static float Positive(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value <= 0f ? fallback : value;
        }

        private static float NonNegative(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value < 0f ? 0f : value;
        }
    }
}
