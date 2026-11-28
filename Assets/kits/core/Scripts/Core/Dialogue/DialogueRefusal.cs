namespace GameKit.Core
{
    public enum DialogueRefusal
    {
        None,

        Finished,

        // 選べる選択肢が出ている節は、選ばずに先へ進めない。
        ChoiceRequired,

        UnknownChoice,
    }
}
