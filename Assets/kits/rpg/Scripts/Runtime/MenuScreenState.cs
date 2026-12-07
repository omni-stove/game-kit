using System;
using System.Collections.Generic;
using GameKit.Runtime;

namespace Rpg.Runtime
{
    // メニューの画面に今見せる物。文は TextLookup で引いた後のもの。
    public sealed class MenuScreenState
    {
        public MenuScreenState(
            MenuPage page,
            string title,
            IReadOnlyList<ListMenuRow> rows,
            int selected,
            IReadOnlyList<ListMenuRow> facts,
            IReadOnlyList<StatRow> stats,
            string detail,
            string message)
        {
            Page = page;
            Title = title ?? string.Empty;
            Rows = rows ?? Array.Empty<ListMenuRow>();
            Selected = selected;
            Facts = facts ?? Array.Empty<ListMenuRow>();
            Stats = stats ?? Array.Empty<StatRow>();
            Detail = detail ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public MenuPage Page { get; }

        // 一覧の見出し。仲間の名前・店や宿の名前など。空なら出さない。
        public string Title { get; }

        public IReadOnlyList<ListMenuRow> Rows { get; }

        public int Selected { get; }

        // 見出しと値の組 (レベル・HP・MP・次のレベルまで・所持金)
        public IReadOnlyList<ListMenuRow> Facts { get; }

        // 仲間のステータス。装備の候補や店の装備を指している間は、付け替えた後の値が After に入る。
        public IReadOnlyList<StatRow> Stats { get; }

        // 指している品の説明。空なら出さない。
        public string Detail { get; }

        // 最後の操作の結果の文。空なら出さない。
        public string Message { get; }
    }
}
