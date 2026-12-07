using System;
using System.Collections.Generic;
using Rts.Core;
using UnityEngine;

namespace Rts.Runtime
{
    // 仮の形 (StandInShapes)・ミニマップ・枠で囲む線・声の命令の点滅の色。差し替えたプレハブには付けない。
    // 陣営の色をここに持たないのは、設定の色覚の組 (AppliedControlSettings.Current.Palette) に従わせるため。陣営の色は Palette から取る。
    [Serializable]
    public sealed class LookColors
    {
        public const float DefaultExploredShade = 0.45f;

        public static readonly IReadOnlyList<Color> DefaultTerrain = Array.AsReadOnly(new[]
        {
            new Color(0.55f, 0.72f, 0.4f),
            new Color(0.45f, 0.42f, 0.4f),
            new Color(0.25f, 0.45f, 0.85f),
            new Color(0.85f, 0.8f, 0.55f),
            new Color(0.2f, 0.45f, 0.22f),
            new Color(0.6f, 0.3f, 0.6f),
        });

        public static readonly Color DefaultFog = new Color(0.03f, 0.03f, 0.05f);
        public static readonly Color DefaultSite = new Color(0.95f, 0.8f, 0.25f);
        public static readonly Color DefaultSelection = new Color(0.4f, 1f, 0.45f);
        public static readonly Color DefaultLandmark = new Color(1f, 1f, 1f);
        public static readonly Color DefaultHealthBar = new Color(0.3f, 0.95f, 0.4f);
        public static readonly Color DefaultPlacement = new Color(0.4f, 1f, 0.45f);
        public static readonly Color DefaultBlockedPlacement = new Color(1f, 0.3f, 0.25f);
        public static readonly Color DefaultVoiceFlash = new Color(1f, 0.95f, 0.35f);

        // visualId で決めないのは、visualId を書かない種類どうしも見分けられるようにするため。
        [SerializeField, Tooltip("地形の仮のタイルとミニマップの色。terrain の並びの順に割り当て、並びが色の数より長ければ初めから繰り返す。空なら既定の色")]
        private List<Color> _terrain = new List<Color>(DefaultTerrain);

        [SerializeField, Tooltip("まだ見たことの無いマスの覆いとミニマップの色")]
        private Color _fog = DefaultFog;

        [SerializeField, Tooltip("見たことはあるが今は見えていないマスの地形に掛ける明るさ (0〜1)")]
        private float _exploredShade = DefaultExploredShade;

        [SerializeField, Tooltip("資源の置き場の仮の形とミニマップの色")]
        private Color _site = DefaultSite;

        [SerializeField, Tooltip("選択の輪の仮の形と、枠で囲む線の色")]
        private Color _selection = DefaultSelection;

        [SerializeField, Tooltip("目印の仮の柱・名札とミニマップの色")]
        private Color _landmark = DefaultLandmark;

        [SerializeField, Tooltip("仮の体力バーの色")]
        private Color _healthBar = DefaultHealthBar;

        [SerializeField, Tooltip("置ける場所に出す建物の影の色")]
        private Color _placement = DefaultPlacement;

        [SerializeField, Tooltip("置けない場所に出す建物の影の色")]
        private Color _blockedPlacement = DefaultBlockedPlacement;

        [SerializeField, Tooltip("声の命令を受けた物と行き先の点滅の色。地図の仮の輪とミニマップに使う")]
        private Color _voiceFlash = DefaultVoiceFlash;

        public LookColors()
        {
        }

        public LookColors(
            IEnumerable<Color> terrain = null,
            Color? fog = null,
            float exploredShade = DefaultExploredShade,
            Color? site = null,
            Color? selection = null,
            Color? landmark = null,
            Color? healthBar = null,
            Color? placement = null,
            Color? blockedPlacement = null,
            Color? voiceFlash = null)
        {
            _terrain = new List<Color>(terrain ?? DefaultTerrain);
            _fog = fog ?? DefaultFog;
            _exploredShade = exploredShade;
            _site = site ?? DefaultSite;
            _selection = selection ?? DefaultSelection;
            _landmark = landmark ?? DefaultLandmark;
            _healthBar = healthBar ?? DefaultHealthBar;
            _placement = placement ?? DefaultPlacement;
            _blockedPlacement = blockedPlacement ?? DefaultBlockedPlacement;
            _voiceFlash = voiceFlash ?? DefaultVoiceFlash;
        }

        public static LookColors Default { get; } = new LookColors();

        public IReadOnlyList<Color> TerrainColors => _terrain != null && _terrain.Count > 0 ? _terrain : DefaultTerrain;

        public Color Fog => _fog;

        // Inspector で範囲の外や数でない値を入れても、色が裏返ったり消えたりしないよう読むときに戻す。
        public float ExploredShade => float.IsNaN(_exploredShade) || float.IsInfinity(_exploredShade) ? DefaultExploredShade : Mathf.Clamp01(_exploredShade);

        public Color Site => _site;

        public Color Selection => _selection;

        public Color Landmark => _landmark;

        public Color HealthBar => _healthBar;

        public Color Placement => _placement;

        public Color BlockedPlacement => _blockedPlacement;

        public Color VoiceFlash => _voiceFlash;

        public Color Terrain(Content content, string terrainId)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            var colors = TerrainColors;
            return colors[Palette.IndexOf(content.Terrain.Items, terrainId, t => t.Id, "terrain") % colors.Count];
        }

        public Color Explored(Color color)
        {
            return Palette.Shade(color, ExploredShade);
        }
    }
}
