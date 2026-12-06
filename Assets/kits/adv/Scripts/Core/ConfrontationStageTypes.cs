namespace Adv.Core
{
    public static class ConfrontationStageTypes
    {
        // StageTypeSet.Default はノベルだけを持つので、対決と結末を遊ぶゲームはこれで足した組を CaseContentJson.Read に渡す。
        public static StageTypeSet AddTo(StageTypeSet types = null)
        {
            return (types ?? StageTypeSet.Default).With(new ConfrontationStageType()).With(new EndingStageType());
        }
    }
}
