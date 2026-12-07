using System;
using System.Collections.Generic;
using GameKit.Core;
using Shooter.Protocol;

namespace Shooter.NetV2
{
    // core の ClientVoice はシューターのスナップショットを知らないので、ここで参加者 Id とチームの組に読み替えて ClientVoice.ApplyTeams に渡す。
    public static class SnapshotTeams
    {
        // 差分を埋め終えていないスナップショットはチームが正しくないので、teams に触れずに偽を返す。
        public static bool TryCollect(SnapshotMessage snapshot, Dictionary<int, Team> teams)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (teams == null)
            {
                throw new ArgumentNullException(nameof(teams));
            }

            if (!snapshot.IsComplete)
            {
                return false;
            }

            teams.Clear();
            var players = snapshot.Players;
            for (var i = 0; i < players.Count; i++)
            {
                ref var player = ref players[i];
                teams[player.PlayerId] = player.Team;
            }

            return true;
        }
    }
}
