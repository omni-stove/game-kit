namespace GameKit.Core
{
    // SaveMenuModel.Decide が呼び手に任せること。一覧を開くところまでは SaveMenuModel が受け持つ。
    public enum SaveMenuAction
    {
        // 何もしない。行が無いか、開こうとした一覧に行が無かった
        None,

        // ロードやセーブのスロットの一覧を上に開いた
        Opened,

        // 最も新しい保存から続ける
        Continue,

        // はじめから遊ぶ
        NewGame,

        // タイトルへ戻る
        ToTitle,

        // SlotNumber のスロットへ書く
        Save,

        // SlotNumber のスロットから読む
        Load,
    }
}
