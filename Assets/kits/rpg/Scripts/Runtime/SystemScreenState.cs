using System;
using System.Collections.Generic;

namespace Rpg.Runtime
{
    // タイトル・セーブとロードの一覧・全滅・クリアの画面に今見せる物。文は TextLookup で引いた後のもの。
    public sealed class SystemScreenState
    {
        public SystemScreenState(SystemPage page, string title, IReadOnlyList<ScreenRow> rows, int selected, string message)
        {
            Page = page;
            Title = title ?? string.Empty;
            Rows = rows ?? Array.Empty<ScreenRow>();
            Selected = selected;
            Message = message ?? string.Empty;
        }

        public SystemPage Page { get; }

        // 見出し。ゲームの題名・セーブ・ロードなど。空なら出さない。
        public string Title { get; }

        public IReadOnlyList<ScreenRow> Rows { get; }

        public int Selected { get; }

        // 見出しの下に添える文 (全滅・クリアの文、セーブできなかった理由)。空なら出さない。
        public string Message { get; }
    }
}
