using System.Collections.Generic;

namespace Adv.Runtime
{
    // ブートストラップが鳴らす効果音のキー。sounds.json の sounds の key と、SoundCatalog のクリップの Id に書く。
    public static class SoundKeys
    {
        // 台詞を送ったときと、証言の文を送ったとき
        public const string Advance = "advance";

        // 選択肢・一覧・バックログ・調べる所のカーソルを動かしたとき
        public const string Cursor = "cursor";

        // 選択肢や一覧の項目を選んだとき
        public const string Choose = "choose";

        // 証拠品を手に入れたとき
        public const string Evidence = "evidence";

        // 対決で証拠品を突き付けたとき (正誤が出る前)
        public const string Present = "present";

        // 対決で正しい証拠品を突き付けたか、推理を当てたとき
        public const string Correct = "correct";

        // 対決で間違えたときと、セーブ・ロードできなかったとき
        public const string Wrong = "wrong";

        public static readonly IReadOnlyList<string> All = new[] { Advance, Cursor, Choose, Evidence, Present, Correct, Wrong };
    }
}
