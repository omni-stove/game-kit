using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の一覧。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 見出し・添える文・行・説明を上から並べる。置き場所と大きさは仮の画面を作ったゲームが替える。
    [DisallowMultipleComponent]
    public sealed class StandInListMenuView : ListMenuView
    {
        public const float DefaultWidthFraction = 0.5f;
        public const float DefaultTopFraction = 0.1f;
        public const float DefaultMessageHeightPixels = 48f;
        public const float DefaultDetailHeightPixels = 60f;
        public const float DefaultShadeAlpha = 0.6f;
        public const int DefaultDrawDepth = -5;

        private ListMenuState _state;
        private bool _visible;
        private GUIStyle _messageStyle;
        private GUIStyle _detailStyle;

        public bool IsVisible => _visible;

        // 最後に Show で受けた物。まだ受けていなければ null
        public ListMenuState Current => _state;

        public string Title => _state != null ? _state.Title : string.Empty;

        // 行の文 (ListMenuRow.Label) の並び
        public IReadOnlyList<string> Labels
        {
            get
            {
                if (_state == null)
                {
                    return Array.Empty<string>();
                }

                var labels = new string[_state.Rows.Count];
                for (var i = 0; i < labels.Length; i++)
                {
                    labels[i] = _state.Rows[i].Label;
                }

                return labels;
            }
        }

        public int Selected => _state != null ? _state.Selected : -1;

        public string Message => _state != null ? _state.Message : string.Empty;

        public string Detail => _state != null ? _state.Detail : string.Empty;

        public StandInListDrawer Drawer { get; } = new StandInListDrawer();

        public float WidthFraction { get; set; } = DefaultWidthFraction;

        public float TopFraction { get; set; } = DefaultTopFraction;

        public float MessageHeightPixels { get; set; } = DefaultMessageHeightPixels;

        public float DetailHeightPixels { get; set; } = DefaultDetailHeightPixels;

        // true なら画面全体を暗くしてから描く。タイトルや全滅のように、後ろの画面を止めて覆う一覧に使う。
        public bool Covers { get; set; }

        public float ShadeAlpha { get; set; } = DefaultShadeAlpha;

        // 小さいほど手前に描く。後ろに置く画面より小さくする。
        public int DrawDepth { get; set; } = DefaultDrawDepth;

        public override void Show(ListMenuState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        // bounds は OnGUI の座標でのセーフエリア。見出しから下へ並べる欄の左上と幅を返す。高さは bounds の下の縁まで。
        public Rect ContentRect(Rect bounds)
        {
            var width = bounds.width * WidthFraction;
            var top = bounds.y + (bounds.height * TopFraction);
            return new Rect(bounds.x + ((bounds.width - width) / 2f), top, width, bounds.yMax - top);
        }

        private void OnGUI()
        {
            if (!_visible || _state == null)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _messageStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _detailStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true };

            GUI.depth = DrawDepth;
            if (Covers)
            {
                var color = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, ShadeAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = color;
            }

            // 暗くするのは画面いっぱいのまま、文と行はセーフエリアの内に置く。
            var content = ContentRect(SafeAreaScreen.GuiRect());
            var width = content.width;
            var x = content.x;
            var y = Drawer.DrawTitle(x, content.y, width, _state.Title);
            if (_state.Message.Length > 0)
            {
                GUI.Label(new Rect(x, y, width, MessageHeightPixels), _state.Message, _messageStyle);
                y += MessageHeightPixels + Drawer.GapPixels;
            }

            y = Drawer.DrawRows(x, y, width, _state.Rows, _state.Selected);
            if (_state.Detail.Length > 0)
            {
                GUI.Box(new Rect(x, y, width, DetailHeightPixels), _state.Detail, _detailStyle);
            }
        }
    }
}
