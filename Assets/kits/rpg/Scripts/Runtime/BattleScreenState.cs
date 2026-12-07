using System;
using System.Collections.Generic;
using GameKit.Runtime;

namespace Rpg.Runtime
{
    // 戦闘の画面に今見せる物。文は TextLookup で引いた後のもの。
    public sealed class BattleScreenState
    {
        public BattleScreenState(
            BattlePhase phase,
            string message,
            IReadOnlyList<BattlerRow> party,
            IReadOnlyList<BattlerRow> enemies,
            string title,
            IReadOnlyList<ListMenuRow> rows,
            int selected,
            IReadOnlyList<DamagePopup> popups)
        {
            Phase = phase;
            Message = message ?? string.Empty;
            Party = party ?? Array.Empty<BattlerRow>();
            Enemies = enemies ?? Array.Empty<BattlerRow>();
            Title = title ?? string.Empty;
            Rows = rows ?? Array.Empty<ListMenuRow>();
            Selected = selected;
            Popups = popups ?? Array.Empty<DamagePopup>();
        }

        public BattlePhase Phase { get; }

        // 今の出来事か決着の文。空なら出さない。
        public string Message { get; }

        public IReadOnlyList<BattlerRow> Party { get; }

        public IReadOnlyList<BattlerRow> Enemies { get; }

        // 一覧の見出し。指示を選んでいる仲間の名前
        public string Title { get; }

        // 指示・スキルか道具・相手の一覧。選んでいないときは空
        public IReadOnlyList<ListMenuRow> Rows { get; }

        public int Selected { get; }

        public IReadOnlyList<DamagePopup> Popups { get; }
    }
}
