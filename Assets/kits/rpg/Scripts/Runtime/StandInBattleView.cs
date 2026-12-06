using System.Globalization;
using UnityEngine;

namespace Rpg.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の戦闘の画面。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // HP と MP は見出しの文でなく棒と数で示し、指している項目や相手は四角の印で示して、仮の部品に文言を持たせない。
    [DisallowMultipleComponent]
    public sealed class StandInBattleView : BattleView
    {
        public const float MarginPixels = 16f;
        public const float GapPixels = 6f;
        public const float MessageHeightPixels = 40f;
        public const float PartyWidthFraction = 0.55f;
        public const float PartyRowHeightPixels = 40f;
        public const float BarHeightPixels = 6f;
        public const float ListWidthFraction = 0.3f;
        public const float RowHeightPixels = 30f;
        public const float TitleHeightPixels = 24f;
        public const float MarkSizePixels = 10f;
        public const float PopupRisePixels = 30f;
        public const float PopupWidthPixels = 80f;
        public const float PopupHeightPixels = 28f;
        public const float DisabledAlpha = 0.4f;
        public const float DownAlpha = 0.5f;

        public static readonly Color HpColor = new Color(0.35f, 0.85f, 0.4f);
        public static readonly Color MpColor = new Color(0.35f, 0.55f, 0.95f);
        public static readonly Color DamageColor = Color.white;
        public static readonly Color CriticalColor = new Color(1f, 0.85f, 0.2f);
        public static readonly Color HealColor = new Color(0.5f, 1f, 0.55f);

        private BattleScreenState _state;
        private bool _visible;
        private GUIStyle _boxStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _popupStyle;

        public bool IsVisible => _visible;

        public BattleScreenState Current => _state;

        public override void Show(BattleScreenState state)
        {
            _state = state ?? throw new System.ArgumentNullException(nameof(state));
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        private void OnGUI()
        {
            if (!_visible || _state == null)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _boxStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _labelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
            _valueStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
            _popupStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 22 };

            if (_state.Message.Length > 0)
            {
                GUI.Box(new Rect(MarginPixels, MarginPixels, Screen.width - (2f * MarginPixels), MessageHeightPixels), _state.Message, _boxStyle);
            }

            DrawEnemies();
            var partyTop = DrawParty();
            DrawList(partyTop);
            DrawPopups(partyTop);
        }

        private void DrawEnemies()
        {
            foreach (var enemy in _state.Enemies)
            {
                if (enemy.IsDown || !enemy.Viewport.HasValue)
                {
                    continue;
                }

                var point = ToScreen(enemy.Viewport.Value);
                GUI.Label(new Rect(point.x - (PopupWidthPixels / 2f), point.y - PopupHeightPixels, PopupWidthPixels, PopupHeightPixels), enemy.Name, _boxStyle);
                if (enemy.IsTargeted)
                {
                    GUI.DrawTexture(
                        new Rect(point.x - (MarkSizePixels / 2f), point.y - PopupHeightPixels - MarkSizePixels - GapPixels, MarkSizePixels, MarkSizePixels),
                        Texture2D.whiteTexture);
                }
            }
        }

        // 仲間の行を画面の右下に積み、いちばん上の行の y を返す。
        private float DrawParty()
        {
            var width = Screen.width * PartyWidthFraction;
            var x = Screen.width - MarginPixels - width;
            var top = Screen.height - MarginPixels - (_state.Party.Count * (PartyRowHeightPixels + GapPixels));
            for (var i = 0; i < _state.Party.Count; i++)
            {
                var member = _state.Party[i];
                var row = new Rect(x, top + (i * (PartyRowHeightPixels + GapPixels)), width, PartyRowHeightPixels);
                var color = GUI.color;
                if (member.IsDown)
                {
                    GUI.color = new Color(color.r, color.g, color.b, DownAlpha);
                }

                GUI.Box(row, GUIContent.none);
                var half = row.width / 2f;
                GUI.Label(new Rect(row.x + GapPixels, row.y, half, row.height - BarHeightPixels), member.Name, _labelStyle);
                GUI.Label(
                    new Rect(row.x + half, row.y, half - GapPixels, row.height - BarHeightPixels),
                    Number(member.Hp) + "/" + Number(member.MaxHp) + "  " + Number(member.Mp) + "/" + Number(member.MaxMp),
                    _valueStyle);
                DrawBar(new Rect(row.x + GapPixels, row.yMax - (2f * BarHeightPixels), half - (2f * GapPixels), BarHeightPixels / 2f), member.Hp, member.MaxHp, HpColor);
                DrawBar(new Rect(row.x + half, row.yMax - (2f * BarHeightPixels), half - GapPixels, BarHeightPixels / 2f), member.Mp, member.MaxMp, MpColor);
                GUI.color = color;
                if (member.IsActing || member.IsTargeted)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }
            }

            return top;
        }

        private void DrawList(float partyTop)
        {
            if (_state.Rows.Count == 0)
            {
                return;
            }

            var width = Screen.width * ListWidthFraction;
            var x = MarginPixels + MarkSizePixels + GapPixels;
            var height = (_state.Title.Length > 0 ? TitleHeightPixels : 0f) + (_state.Rows.Count * (RowHeightPixels + GapPixels));
            var y = Mathf.Min(partyTop, Screen.height - MarginPixels - height);
            if (_state.Title.Length > 0)
            {
                GUI.Label(new Rect(x, y, width, TitleHeightPixels), _state.Title, _labelStyle);
                y += TitleHeightPixels;
            }

            for (var i = 0; i < _state.Rows.Count; i++)
            {
                var entry = _state.Rows[i];
                var row = new Rect(x, y, width, RowHeightPixels);
                var color = GUI.color;
                if (!entry.Enabled)
                {
                    GUI.color = new Color(color.r, color.g, color.b, DisabledAlpha);
                }

                GUI.Box(row, GUIContent.none);
                GUI.Label(new Rect(row.x + GapPixels, row.y, row.width - (2f * GapPixels), row.height), entry.Label, _labelStyle);
                if (entry.Value.Length > 0)
                {
                    GUI.Label(new Rect(row.x + GapPixels, row.y, row.width - (2f * GapPixels), row.height), entry.Value, _valueStyle);
                }

                GUI.color = color;
                if (i == _state.Selected)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }

                y += RowHeightPixels + GapPixels;
            }
        }

        private void DrawPopups(float partyTop)
        {
            var partyWidth = Screen.width * PartyWidthFraction;
            var partyX = Screen.width - MarginPixels - partyWidth;
            foreach (var popup in _state.Popups)
            {
                Vector2? anchor = null;
                foreach (var enemy in _state.Enemies)
                {
                    if (enemy.Id == popup.BattlerId && enemy.Viewport.HasValue)
                    {
                        anchor = ToScreen(enemy.Viewport.Value);
                    }
                }

                for (var i = 0; i < _state.Party.Count && !anchor.HasValue; i++)
                {
                    if (_state.Party[i].Id == popup.BattlerId)
                    {
                        anchor = new Vector2(partyX + (partyWidth / 2f), partyTop + (i * (PartyRowHeightPixels + GapPixels)));
                    }
                }

                if (!anchor.HasValue)
                {
                    continue;
                }

                var point = anchor.Value - new Vector2(0f, popup.Age * PopupRisePixels);
                var color = GUI.color;
                var tint = popup.Heal ? HealColor : popup.Critical ? CriticalColor : DamageColor;
                GUI.color = new Color(tint.r, tint.g, tint.b, 1f - popup.Age);
                GUI.Label(new Rect(point.x - (PopupWidthPixels / 2f), point.y - PopupHeightPixels, PopupWidthPixels, PopupHeightPixels), Number(popup.Amount), _popupStyle);
                GUI.color = color;
            }
        }

        private static void DrawBar(Rect rect, int value, int max, Color tint)
        {
            var color = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, color.a * DownAlpha);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(tint.r, tint.g, tint.b, color.a);
            var fill = max > 0 ? Mathf.Clamp01((float)value / max) : 0f;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * fill, rect.height), Texture2D.whiteTexture);
            GUI.color = color;
        }

        // ビューポートは左下が原点で、OnGUI は左上が原点なので上下を返す。
        private static Vector2 ToScreen(Vector2 viewport)
        {
            return new Vector2(viewport.x * Screen.width, (1f - viewport.y) * Screen.height);
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
