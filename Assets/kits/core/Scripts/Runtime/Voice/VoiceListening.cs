namespace GameKit.Runtime
{
    public enum VoiceListening
    {
        Idle,

        // 押して話すキーを押しているか、声を拾っている。
        Listening,

        // 拾った声を文字にし、命令に照らしている。
        Recognizing,
    }
}
