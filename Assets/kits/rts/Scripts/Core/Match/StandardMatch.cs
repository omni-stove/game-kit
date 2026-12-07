using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 移動・戦闘・霧 (Battle) と採集・建設・生産 (RtsEconomy) を載せた試合。マウスでも声でも、同じ組み立ての試合を遊ぶ。
    // Battle を先に回すのは、経済の生産が出したユニットを、その刻みの撃ち合いの後に置くため。
    // AI は Battle と RtsEconomy の後に回す。その刻みの撃ち合いと生産を見てから次の命令を決めるため。
    public sealed class StandardMatch
    {
        private readonly List<EnemyAi> _ais = new List<EnemyAi>();

        // ai を渡せば、aiFactionIds の陣営をその難しさの EnemyAi が動かす。AI の難しさが内容に合わなければ ArgumentException。
        public StandardMatch(
            Content content,
            MovementSpec movement = null,
            CombatSpec combat = null,
            RtsEconomySpec economy = null,
            string mapId = null,
            int seed = 0,
            AiDifficultySpec ai = null,
            IReadOnlyList<string> aiFactionIds = null)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            Battle = new Battle(movement, combat);
            Economy = new RtsEconomy(content, economy);
            var orders = Economy.RegisterOrders(Battle.Register(new OrderKinds()));
            var systems = new List<IMatchSystem> { Battle, Economy };
            if (ai != null && aiFactionIds != null)
            {
                var map = mapId == null ? content.Maps[0] : content.FindMap(mapId);
                foreach (var factionId in aiFactionIds)
                {
                    if (!HasStart(map, factionId))
                    {
                        throw new ArgumentException("the faction '" + factionId + "' has no start on the map '" + map.Id + "', so no ai can play it", nameof(aiFactionIds));
                    }

                    var enemy = new EnemyAi(factionId, ai, Battle, Economy);
                    _ais.Add(enemy);
                    systems.Add(enemy);
                }
            }

            Game = new Game(content, new MatchSetup(mapId, seed, orders, null, systems));

            // 刻みを進める前でも霧を読めるようにする。
            Battle.Sync(Game);
        }

        public Game Game { get; }

        public Battle Battle { get; }

        public RtsEconomy Economy { get; }

        // 陣営を動かしている AI。AI を渡さずに作れば空。
        public IReadOnlyList<EnemyAi> Ais => _ais;

        // 試合の始めに置く陣営のうち、except 以外のもの。人が動かさない陣営に AI を付けるのに使う。
        public static IReadOnlyList<string> OtherStarts(MapSpec map, string except)
        {
            _ = map ?? throw new ArgumentNullException(nameof(map));
            var ids = new List<string>();
            foreach (var start in map.Starts)
            {
                if (start.FactionId != except)
                {
                    ids.Add(start.FactionId);
                }
            }

            return ids;
        }

        private static bool HasStart(MapSpec map, string factionId)
        {
            foreach (var start in map.Starts)
            {
                if (start.FactionId == factionId)
                {
                    return true;
                }
            }

            return false;
        }

        public static MovementSpec ReadMovement(ContentSource source, ICollection<string> problems)
        {
            _ = problems ?? throw new ArgumentNullException(nameof(problems));
            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return MovementSpec.Default;
            }

            try
            {
                return MovementJson.Parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return MovementSpec.Default;
            }
        }

        public static CombatSpec ReadCombat(ContentSource source, Content content, ICollection<string> problems)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            _ = problems ?? throw new ArgumentNullException(nameof(problems));
            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return CombatSpec.Default;
            }

            try
            {
                return CombatJson.Parse(source.Text, source.Name, content.Units, content.Buildings, content.Terrain, TargetPickers.Standard());
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return CombatSpec.Default;
            }
        }

        // 陣営がいまユニット・建物を見ているか。自分の陣営のものは見えている。
        public bool CanSee(string factionId, int entityId)
        {
            return Battle.CanSee(factionId, entityId);
        }

        public bool IsArmed(Unit unit)
        {
            _ = unit ?? throw new ArgumentNullException(nameof(unit));
            return Battle.Combat.ForUnit(unit.TypeId).Weapon != null;
        }

        public bool IsWorker(Unit unit)
        {
            _ = unit ?? throw new ArgumentNullException(nameof(unit));
            return Economy.Spec.TryFindWorker(unit.TypeId, out _);
        }
    }
}
