namespace GameKit.Core
{
    public enum DialogueRefusal
    {
        None,

        Finished,

        // 選べる選択肢が出ている節は、選ばずに先へ進めない。
        ChoiceRequired,

        UnknownChoice,

        // 台詞を送る入力と決める入力を同じボタンにしても、選択肢が出た瞬間の連打で決まらないよう、Confirm は台詞を送らない。
        NoChoices,
    }
}
