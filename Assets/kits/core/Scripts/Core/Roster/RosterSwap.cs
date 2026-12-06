namespace GameKit.Core
{
    public readonly struct RosterSwap
    {
        public RosterSwap(RosterSwapRefusal refusal, RosterMember outgoing, RosterMember incoming, bool forced)
        {
            Refusal = refusal;
            Outgoing = outgoing;
            Incoming = incoming;
            Forced = forced;
        }

        public RosterSwapRefusal Refusal { get; }

        public bool Succeeded => Refusal == RosterSwapRefusal.None;

        public RosterMember Outgoing { get; }

        public RosterMember Incoming { get; }

        // 出ているメンバーが倒れて自動で替えたとき true。演出を手の交代と分けられるようにするため。
        public bool Forced { get; }

        public static RosterSwap Refused(RosterSwapRefusal refusal, RosterMember active)
        {
            return new RosterSwap(refusal, active, null, false);
        }
    }
}
