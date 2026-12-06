namespace Rpg.Runtime
{
    public enum SystemPage
    {
        // タイトルもセーブの一覧も出していない
        Closed,

        // 続きから・ロード・はじめから
        Title,

        // 読み込むスロット。保存のあるものだけを並べる
        Load,

        // 書き込むスロット。宿やセーブの場所のイベントから開く
        Save,

        // 全滅した。タイトルへ戻る
        GameOver,

        // ボスを倒して冒険を終えた。タイトルへ戻る
        Cleared,
    }
}
