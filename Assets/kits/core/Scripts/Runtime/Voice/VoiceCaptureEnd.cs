namespace GameKit.Runtime
{
    public enum VoiceCaptureEnd
    {
        // 押して話すキーを離した。
        Released,

        // 音の大きさで決める方式で、無音が続いた。
        Silence,

        // 最長の秒に達した。
        MaxLength,

        // マイクを替えた・止めたなどで、話している途中で取り込みが切れた。
        Interrupted,
    }
}
