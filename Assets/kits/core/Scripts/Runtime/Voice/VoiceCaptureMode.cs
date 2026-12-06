namespace GameKit.Runtime
{
    public enum VoiceCaptureMode
    {
        // キーを押している間だけ取り込む。
        PushToTalk,

        // 音の大きさで話し始めと終わりを決める。
        VoiceActivity,
    }
}
