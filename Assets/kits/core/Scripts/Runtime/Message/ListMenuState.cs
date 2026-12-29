using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Runtime
{
    // 見出し・行・指している行・添える文の一覧 (タイトル・セーブとロード・移動先や証拠品の一覧など) に今見せる物。文は TextLookup で引いた後のもの。
    public sealed class ListMenuState
    {
        public ListMenuState(string title, IReadOnlyList<ListMenuRow> rows, int selected, string message = null, string detail = null)
        {
            // 話者名と同じキーの名前も来るので、ルビを出さないここで記法を除く。
            Title = RubyText.BodyOf(title);
            Rows = Copy(rows);
            Selected = selected;
            Message = RubyText.BodyOf(message);
            Detail = RubyText.BodyOf(detail);
        }

        // 見出し。空なら出さない。
        public string Title { get; }

        public IReadOnlyList<ListMenuRow> Rows { get; }

        // Rows の中の今指している番号。どれも指していなければ範囲の外。
        public int Selected { get; }

        // 見出しの下に添える文 (全滅・クリアの文、セーブできなかった理由)。空なら出さない。
        public string Message { get; }

        // 指している行の説明。空なら出さない。
        public string Detail { get; }

        // 見出し・添える文・説明をキーで受けて text で引く。空のキーは引かずに空の文にする。行は値や保存の中身を組み合わせることがあるので、引いた後の物を受ける。
        public static ListMenuState Look(
            TextLookup text,
            string titleKey,
            IReadOnlyList<ListMenuRow> rows,
            int selected,
            string messageKey = null,
            string detailKey = null)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            return new ListMenuState(Get(text, titleKey), rows, selected, Get(text, messageKey), Get(text, detailKey));
        }

        // 行の文をすべてキーで受けて text で引く。
        public static ListMenuRow[] LabelRows(TextLookup text, IReadOnlyList<string> labelKeys)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (labelKeys == null)
            {
                throw new ArgumentNullException(nameof(labelKeys));
            }

            var rows = new ListMenuRow[labelKeys.Count];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new ListMenuRow(Get(text, labelKeys[i]));
            }

            return rows;
        }

        private static string Get(TextLookup text, string key)
        {
            return string.IsNullOrEmpty(key) ? string.Empty : text.Get(key);
        }

        // 呼び出し側が後で並びを書き換えても、渡した後の見た目を変えないよう写す。
        private static IReadOnlyList<ListMenuRow> Copy(IReadOnlyList<ListMenuRow> rows)
        {
            if (rows == null || rows.Count == 0)
            {
                return Array.Empty<ListMenuRow>();
            }

            var copy = new ListMenuRow[rows.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = rows[i];
            }

            return Array.AsReadOnly(copy);
        }
    }
}
