using GameKit.Core;

namespace Adv.Core
{
    public sealed class NovelStage
    {
        public NovelStage(string scriptId, string placeId = null)
        {
            ScriptId = SpecLists.Id(scriptId, nameof(scriptId));
            PlaceId = SpecGuard.ReferenceId(placeId);
        }

        // scripts.json のスクリプトの Id
        public string ScriptId { get; }

        // places.json の場所の Id。背景はこの場所のものを出す。空なら背景を出さない。
        public string PlaceId { get; }
    }
}
