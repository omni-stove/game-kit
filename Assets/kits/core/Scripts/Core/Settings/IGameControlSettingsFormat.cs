using System.Collections.Generic;

namespace GameKit.Core
{
    public interface IGameControlSettingsFormat
    {
        IGameControlSettings Defaults { get; }

        // version を渡すのは、ControlSettings.GameSectionVersion より古い版はゲームの値も根に並べていたため。
        // その版では fields は根そのものになり、根の知らないキーはゲームではなく ControlSettings が知らせる。
        IGameControlSettings Read(IReadOnlyDictionary<string, object> fields, int version, string path, ICollection<string> problems);

        // 古い版の根のキーを ControlSettings が知らないキーとして知らせないよう、ゲームが読むキーかを聞く。
        bool IsLegacyRootKey(string key, int version);
    }
}
