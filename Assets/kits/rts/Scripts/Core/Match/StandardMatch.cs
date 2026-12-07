using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 移動・戦闘・霧 (Battle) と採集・建設・生産 (RtsEconomy) を載せた試合。マウスでも声でも、同じ組み立ての試合を遊ぶ。
    // Battle を先に回すのは、経済の生産が出したユニットを、その刻みの撃ち合いの後に置くため。
    public sealed class StandardMatch
    {
        public StandardMatch(
            Content content,
            MovementSpec movement = null,
            CombatSpec combat = null,
            RtsEconomySpec economy = null,
            string mapId = null,
            int seed = 0)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            Battle = new Battle(movement, combat);
            Economy = new RtsEconomy(content, economy);
            var orders = Economy.RegisterOrders(Battle.Register(new OrderKinds()));
            Game = new Game(content, new MatchSetup(mapId, seed, orders, null, new IMatchSystem[] { Battle, Economy }));

            // 刻みを進める前でも霧を読めるようにする。
            Battle.Sync(Game);
        }

        public Game Game { get; }

        public Battle Battle { get; }

        public RtsEconomy Economy { get; }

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
