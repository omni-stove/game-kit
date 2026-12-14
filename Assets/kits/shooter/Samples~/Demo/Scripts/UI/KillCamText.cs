using GameKit.Core;
using Shooter.Core;

namespace Shooter.Runtime
{
    public static class KillCamText
    {
        public static LocalizedText Caption(LocalizedText killer)
        {
            return new LocalizedText("hud.killCam.caption", killer);
        }

        public static LocalizedText Caption(KillCamStatus status, IParticipants participants)
        {
            return Caption(Killer(status, participants));
        }

        // GameObject の名前はシーンやプレハブの名前がそのまま出るので使わず、敵はデータのキー、プレイヤーは名簿の表示名で出す
        public static LocalizedText Killer(KillCamStatus status, IParticipants participants)
        {
            if (status.IsEnemyKiller)
            {
                return new LocalizedText(status.KillerNameKey);
            }

            if (!status.HasKiller)
            {
                return LocalizedText.Literal("-");
            }

            return participants != null && participants.TryGet(status.KillerId, out var participant) && participant.Name.Length > 0
                ? LocalizedText.Literal(participant.Name)
                : LocalizedText.Literal(KillFeedText.Unknown(status.KillerId));
        }
    }
}
