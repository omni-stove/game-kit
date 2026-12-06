using System.Globalization;

namespace Rts.Core
{
    // 試合の出来事を [Rts] のログの 1 行にする。命令を終えた (OrderDone) は毎刻み多く出るので行にしない。
    // 名前に Rts を付けるのは、GameKit.Core の MatchLog と両方の名前空間を使うファイルで取り違えないため。
    public static class RtsMatchLog
    {
        // 行にしない出来事なら null。
        public static string Describe(MatchEvent e)
        {
            switch (e.Kind)
            {
                case MatchEventKind.UnitSpawned:
                    return Line(e.Tick, "faction '" + e.FactionId + "' got unit " + Number(e.EntityId) + " ('" + e.TypeId + "')");
                case MatchEventKind.UnitDestroyed:
                    return Line(e.Tick, "unit " + Number(e.EntityId) + " ('" + e.TypeId + "') of faction '" + e.FactionId + "' was destroyed");
                case MatchEventKind.BuildingPlaced:
                    return Line(e.Tick, "faction '" + e.FactionId + "' placed building " + Number(e.EntityId) + " ('" + e.TypeId + "')");
                case MatchEventKind.BuildingDestroyed:
                    return Line(e.Tick, "building " + Number(e.EntityId) + " ('" + e.TypeId + "') of faction '" + e.FactionId + "' was destroyed");
                case MatchEventKind.SiteDepleted:
                    return Line(e.Tick, "site " + Number(e.EntityId) + " ('" + e.TypeId + "') is depleted");
                case MatchEventKind.OrderRefused:
                    return Line(e.Tick, "unit " + Number(e.EntityId) + " of faction '" + e.FactionId + "' refused the order '" + e.TypeId + "'");
                case MatchEventKind.OrderFailed:
                    return Line(e.Tick, "unit " + Number(e.EntityId) + " of faction '" + e.FactionId + "' gave up the order '" + e.TypeId + "'");
                case MatchEventKind.FactionDefeated:
                    return Log.FactionDefeated(e.Tick, e.FactionId);
                case MatchEventKind.Ended:
                    return Log.Ended(e.Tick, e.FactionId);
                default:
                    return null;
            }
        }

        public static string Describe(EconomyEvent e)
        {
            switch (e.Kind)
            {
                case EconomyEventKind.Delivered:
                    return Line(e.Tick, "unit " + Number(e.EntityId) + " of faction '" + e.FactionId + "' delivered " + Number(e.Amount) + " '" + e.TypeId + "'");
                case EconomyEventKind.Constructed:
                    return Line(e.Tick, "faction '" + e.FactionId + "' finished building " + Number(e.EntityId) + " ('" + e.TypeId + "')");
                case EconomyEventKind.Produced:
                    return Line(e.Tick, "building " + Number(e.SourceId) + " of faction '" + e.FactionId + "' produced unit " + Number(e.EntityId) + " ('" + e.TypeId + "')");
                case EconomyEventKind.ProductionBlocked:
                    return Line(e.Tick, "building " + Number(e.EntityId) + " of faction '" + e.FactionId + "' cannot make '" + e.TypeId + "' until the population cap rises");
                default:
                    return null;
            }
        }

        public static string Issued(int tick, string factionId, string orderKindId, int unitCount)
        {
            return Line(tick, "faction '" + factionId + "' ordered " + Number(unitCount) + " unit(s) to '" + orderKindId + "'");
        }

        // 経済の頼み (生産・建設・集合地点) を断った訳。what は頼んだ物の Id。
        public static string Refused(int tick, string factionId, string what, EconomyRefusal refusal)
        {
            return Line(tick, "faction '" + factionId + "' could not get '" + what + "': " + refusal);
        }

        public static string Queued(int tick, string factionId, int buildingId, string unitId)
        {
            return Line(tick, "faction '" + factionId + "' queued '" + unitId + "' at building " + Number(buildingId));
        }

        public static string Started(string mapId, string factionId)
        {
            return Log.Tag + " the match on map '" + mapId + "' started; playing faction '" + factionId + "'";
        }

        private static string Line(int tick, string text)
        {
            return Log.Tag + " tick " + Number(tick) + " " + text;
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
