namespace GameKit.Runtime
{
    // make whisper がライブラリを作れる OS。Windows・macOS・Linux 以外は Unsupported。
    public enum WhisperPlatform
    {
        Unsupported,
        Windows,
        MacOS,
        Linux,
    }
}
