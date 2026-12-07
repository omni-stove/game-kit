using GameKit.Core;

namespace Adv.Core
{
    public static class ConfrontationStageTypes
    {
        // StageTypeSets.Default はノベルだけを持つので、対決と結末を遊ぶゲームはこれで足した組を CaseContentJson.Read に渡す。
        public static StoryTypeSet<IStageType> AddTo(StoryTypeSet<IStageType> types = null)
        {
            return (types ?? StageTypeSets.Default).With(new ConfrontationStageType()).With(new EndingStageType());
        }
    }
}
