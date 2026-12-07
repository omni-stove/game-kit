using System.Collections.Generic;

namespace GameKit.Editor
{
    // HumanoidModelImport は ExtensionPoints.CreateAll で見つけるので、実装は public な具象クラスにして引数なしのコンストラクターを持たせる。
    public interface IHumanoidLoopedClips
    {
        IEnumerable<string> LoopedClipNames { get; }
    }
}
