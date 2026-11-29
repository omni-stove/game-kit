using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.NetV2
{
    // PartySession の段階 (PartyPhase) とリーダーの状態 (PartyState) を、UI が読む PartyStatus の段階 1 つにまとめる。
    public static class ClientPartyStatus
    {
        public static PartyStatus None { get; } = new PartyStatus(PartyStage.None, null, null, false);

        // EOS のメンバーには表示名が無いので、ProductUserId をそのまま名前にする。
        public static PartyStatus Of(
            PartyPhase phase,
            string partyId,
            string localUserId,
            IReadOnlyList<string> members,
            string leaderUserId,
            PartyState state,
            PartyError error)
        {
            switch (phase)
            {
                case PartyPhase.None:
                    return new PartyStatus(PartyStage.None, null, null, false, error);
                case PartyPhase.Joining:
                    return new PartyStatus(PartyStage.Joining, null, null, false);
                case PartyPhase.Leaving:
                    return new PartyStatus(PartyStage.Leaving, null, null, false);
                case PartyPhase.InParty:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(phase), phase, "unknown party phase");
            }

            var shown = new List<PartyMember>(members?.Count ?? 0);
            var hasLeader = false;
            if (members != null)
            {
                foreach (var member in members)
                {
                    if (string.IsNullOrWhiteSpace(member))
                    {
                        continue;
                    }

                    var isLeader = !hasLeader && string.Equals(member, leaderUserId, StringComparison.OrdinalIgnoreCase);
                    hasLeader |= isLeader;
                    shown.Add(new PartyMember(member, isLeader));
                }
            }

            var inviteCode = ConnectionExtras.IsValidField(partyId, ConnectionExtras.MaxPartyIdLength) ? partyId : null;
            var isLocalLeader = hasLeader
                && localUserId != null
                && string.Equals(leaderUserId, localUserId, StringComparison.OrdinalIgnoreCase);

            // リーダーが一覧に載っていない間は自分をリーダーと見せない (PartyStatus が拒むため)。
            return new PartyStatus(StageOf(state), shown, inviteCode, isLocalLeader);
        }

        public static PartyStage StageOf(PartyState state)
        {
            switch (state)
            {
                case PartyState.Idle:
                    return PartyStage.InParty;
                case PartyState.Searching:
                    return PartyStage.Searching;
                case PartyState.InMatch:
                    return PartyStage.InMatch;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state), state, "unknown party state");
            }
        }
    }
}
