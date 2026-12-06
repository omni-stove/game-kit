using GameKit.Core;

namespace Adv.Core
{
    public sealed class NovelStage
    {
        public NovelStage(string scriptId)
        {
            ScriptId = SpecLists.Id(scriptId, nameof(scriptId));
        }

        // scripts.json のスクリプトの Id
        public string ScriptId { get; }
    }
}
