using GameKit.Net;

namespace Shooter.Protocol
{
    // 範囲の決まり (MessageIdRange) に沿って、接続の Id は GameKit.Net のものをそのまま使う。
    public static class MessageIds
    {
        public const ushort ConnectRequest = ConnectionMessageIds.ConnectRequest;
        public const ushort ConnectAccepted = ConnectionMessageIds.ConnectAccepted;
        public const ushort ConnectRejected = ConnectionMessageIds.ConnectRejected;
        public const ushort ServerDisconnecting = ConnectionMessageIds.ServerDisconnecting;
        public const ushort NetStatsProbe = ConnectionMessageIds.NetStatsProbe;
        public const ushort NetStatsEcho = ConnectionMessageIds.NetStatsEcho;
        public const ushort AntiCheatToServer = ConnectionMessageIds.AntiCheatToServer;
        public const ushort AntiCheatToClient = ConnectionMessageIds.AntiCheatToClient;

        public const ushort Input = 16;
        public const ushort FireRequest = 17;
        public const ushort WeaponActionRequest = 18;
        public const ushort SwitchWeaponRequest = 19;
        public const ushort LoadoutRequest = 20;
        public const ushort ThrowGrenadeRequest = 21;
        public const ushort PingRequest = 22;
        public const ushort ReviveRequest = 23;
        public const ushort InventoryRequest = 24;
        public const ushort VehicleRequest = 25;
        public const ushort VehicleMove = 26;
        public const ushort ChatRequest = 27;
        public const ushort MapVoteRequest = 28;
        public const ushort SpectateRequest = 29;
        public const ushort StreakUseRequest = 30;
        public const ushort DeployRequest = 31;
        public const ushort ReportRequest = 32;
        public const ushort VoteKickRequest = 33;
        public const ushort BuyRequest = 34;
        public const ushort InteractRequest = 35;

        // 36-38 は読む型より先に Id だけを押さえた番号。表 (MessageTable) は型のある Id を予約より先に引くので、型を足した後も予約 (MatchMessages.ReservedIds) から外さずに済む
        public const ushort EmoteRequest = 36;
        public const ushort PickupRequest = 37;
        public const ushort DroneControl = 38;

        public const ushort DetonateRequest = 39;
        public const ushort HordeFortifyRequest = 40;
        public const ushort HolsterRequest = 41;
        public const ushort BreachRequest = 42;
        public const ushort WeaponLightRequest = 43;

        public const ushort Snapshot = 48;
        public const ushort StructureState = 49;
        public const ushort MapVoteState = 50;
        public const ushort VoiceRoster = 51;
        public const ushort VoteKickState = 52;
        public const ushort DoorState = 53;

        public const ushort Shot = 64;
        public const ushort HitConfirm = 65;
        public const ushort DamageTaken = 66;
        public const ushort Killed = 67;
        public const ushort Explosion = 68;
        public const ushort PingPlaced = 69;
        public const ushort PingMoved = 70;
        public const ushort PingLost = 71;
        public const ushort PingRemoved = 72;
        public const ushort Teleported = 73;
        public const ushort ShotIndexCorrected = 74;
        public const ushort IdleWarning = 75;
        public const ushort LoadoutAnswer = 76;
        public const ushort ProjectileSpawned = 77;
        public const ushort ProjectileEnded = 78;
        public const ushort BeamState = 79;
        public const ushort StatusEffect = 80;
        public const ushort AreaEffect = 81;
        public const ushort InventoryState = 82;
        public const ushort VehicleCorrected = 83;
        public const ushort Chat = 84;
        public const ushort StreakActivated = 85;
        public const ushort KillCamClip = 86;
        public const ushort StashState = 87;
        public const ushort BuyAnswer = 88;
        public const ushort PlayerNames = 89;
        public const ushort LockOnWarning = 90;
        public const ushort EmoteState = 91;
    }
}
