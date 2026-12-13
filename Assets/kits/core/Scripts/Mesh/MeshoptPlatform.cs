namespace GameKit.Mesh
{
    // make meshopt がライブラリを作れる OS。Windows・macOS・Linux 以外は Unsupported。
    public enum MeshoptPlatform
    {
        Unsupported,
        Windows,
        MacOS,
        Linux,
    }
}
