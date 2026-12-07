namespace GameKit.Core
{
    public enum SaveMenuPage
    {
        // 続きから・ロード・はじめから。戻るでは閉じない
        Title,

        // 遊んでいる間に開く、セーブ・ロード・タイトルへ戻る
        System,

        // 書き込むスロット。行の Id はスロットの番号
        SaveSlots,

        // 読み込むスロット。保存のあるものだけを並べ、行の Id はスロットの番号
        LoadSlots,

        // 全滅やクリアのあとに出す、タイトルへ戻るだけの一覧。戻るでは閉じない
        Ending,
    }
}
