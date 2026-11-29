namespace GameKit.Core
{
    // 保存では enum の名前でなく VolumeSettings が固定したキーで書くので、名前を変えても保存の形は変わらない。
    public enum VolumeChannel
    {
        Master,
        Effects,
        Music,
        Voice,
    }
}
