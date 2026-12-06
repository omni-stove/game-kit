using Adv.Core;

namespace Adv.Runtime
{
    // Resources.Load の拡張子を除いたパス。事件の JSON と同じ Resources/Adv にある入力の定義を指す。
    public static class ResourcePaths
    {
        public const string Folder = CaseFiles.Folder;
        public const string InputActionsFile = "input";

        public const string InputActionsPath = Folder + "/" + InputActionsFile;
    }
}
