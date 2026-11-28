using System;
using System.Collections.Generic;
using GameKit.Net;

namespace Shooter.Protocol
{
    public static class MatchMessages
    {
        private static readonly ushort[] _reservedIds =
        {
            MessageIds.EmoteRequest,
            MessageIds.PickupRequest,
            MessageIds.DroneControl,
        };

        // 表 (MessageTable) は受けた Id を写して持つので、ここを読み取り専用にすれば作った後の表の予約は変わらない
        public static IReadOnlyList<ushort> ReservedIds { get; } = Array.AsReadOnly(_reservedIds);

        public static bool IsReserved(ushort id)
        {
            return Array.IndexOf(_reservedIds, id) >= 0;
        }

        public static IReadOnlyList<IMessage> CreateClientToServer()
        {
            return new IMessage[]
            {
                new ConnectRequestMessage(),
                new NetStatsProbeMessage(),
                new AntiCheatToServerMessage(),
                new InputMessage(),
                new FireRequestMessage(),
                new WeaponActionRequestMessage(),
                new SwitchWeaponRequestMessage(),
                new LoadoutRequestMessage(),
                new ThrowGrenadeRequestMessage(),
                new PingRequestMessage(),
                new ReviveRequestMessage(),
                new InventoryRequestMessage(),
                new VehicleRequestMessage(),
                new VehicleMoveMessage(),
                new ChatRequestMessage(),
                new MapVoteRequestMessage(),
                new SpectateRequestMessage(),
                new StreakUseRequestMessage(),
                new DeployRequestMessage(),
                new ReportRequestMessage(),
                new VoteKickRequestMessage(),
                new BuyRequestMessage(),
                new InteractRequestMessage(),
                new DroneControlMessage(),
                new PickupRequestMessage(),
                new DetonateRequestMessage(),
                new EmoteRequestMessage(),
                new HordeFortifyRequestMessage(),
                new HolsterRequestMessage(),
                new BreachRequestMessage(),
                new WeaponLightRequestMessage(),
            };
        }

        public static IReadOnlyList<IMessage> CreateServerToClient()
        {
            return new IMessage[]
            {
                new ConnectAcceptedMessage(),
                new ConnectRejectedMessage(),
                new ServerDisconnectingMessage(),
                new NetStatsEchoMessage(),
                new AntiCheatToClientMessage(),
                new SnapshotMessage(),
                new StructureStateMessage(),
                new MapVoteStateMessage(),
                new VoiceRosterMessage(),
                new VoteKickStateMessage(),
                new DoorStateMessage(),
                new ShotMessage(),
                new HitConfirmMessage(),
                new DamageTakenMessage(),
                new KilledMessage(),
                new ExplosionMessage(),
                new PingPlacedMessage(),
                new PingMovedMessage(),
                new PingLostMessage(),
                new PingRemovedMessage(),
                new TeleportedMessage(),
                new ShotIndexCorrectedMessage(),
                new IdleWarningMessage(),
                new LoadoutAnswerMessage(),
                new ProjectileSpawnedMessage(),
                new ProjectileEndedMessage(),
                new BeamStateMessage(),
                new StatusEffectMessage(),
                new AreaEffectMessage(),
                new InventoryStateMessage(),
                new VehicleCorrectedMessage(),
                new ChatMessage(),
                new StreakActivatedMessage(),
                new KillCamClipMessage(),
                new StashStateMessage(),
                new BuyAnswerMessage(),
                new PlayerNamesMessage(),
                new LockOnWarningMessage(),
                new EmoteStateMessage(),
            };
        }

        public static MessageTable CreateServerTable()
        {
            return new MessageTable(CreateClientToServer(), _reservedIds);
        }

        public static MessageTable CreateClientTable()
        {
            return new MessageTable(CreateServerToClient(), _reservedIds);
        }
    }
}
