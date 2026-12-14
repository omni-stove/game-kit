using GameKit.Core;

namespace Rpg.Core
{
    public static class PartyAilmentTurns
    {
        // かかっていなければ 0 を返す。
        public static int RemainingTurns(this PartyAilments ailments, string memberId, string kindId)
        {
            return ailments != null && ailments.Has(memberId, kindId) ? BattleStatusSpec.TurnsOf(ailments.RemainingSeconds(memberId, kindId)) : 0;
        }
    }
}
