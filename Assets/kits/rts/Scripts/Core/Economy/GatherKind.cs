using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // 採集。作業員が資源の置き場の隣で 1 回分を採り、いちばん近い受け取りの建物へ運ぶのを繰り返す。
    // 置き場が尽きたら近くの同じ資源の置き場へ移り、近くに無ければ持っている分を運んで終える。
    internal sealed class GatherKind : IOrderKind
    {
        private readonly RtsEconomy _economy;

        public GatherKind(RtsEconomy economy)
        {
            _economy = economy;
        }

        private enum Phase
        {
            ToSite,
            Mining,
            ToDropOff,
        }

        public string Id => RtsEconomy.GatherKindId;

        public bool Accepts(Game game, Unit unit, Order order)
        {
            _economy.Bind(game);
            return _economy.Spec.TryFindWorker(unit.TypeId, out _)
                && order.Target.Kind == OrderTargetKind.Entity
                && game.TryFindSite(order.Target.EntityId, out _);
        }

        public OrderStatus Advance(Game game, Unit unit, Order order)
        {
            _economy.Spec.TryFindWorker(unit.TypeId, out var worker);
            if (!(unit.OrderState is State state))
            {
                if (!game.TryFindSite(order.Target.EntityId, out var first))
                {
                    return OrderStatus.Failed;
                }

                state = new State(first);

                // 別の資源を持っていたら、混ぜずに先に運ぶ。
                var carried = _economy.CarriedResource(unit.Id);
                if (carried != null && carried != first.ResourceId)
                {
                    state.Phase = Phase.ToDropOff;
                }

                unit.OrderState = state;
            }

            // 段を移るだけの刻みを作らないよう、歩くか採るまで段を進める。段は 3 つなので、その数を超えて回ることはない。
            for (var step = 0; step < 4; step++)
            {
                switch (state.Phase)
                {
                    case Phase.ToSite:
                        {
                            if (!game.TryFindSite(state.SiteId, out var site) || site.Depleted)
                            {
                                var next = _economy.FindNextSite(game, state.ResourceId, state.SiteCell);
                                if (next == null)
                                {
                                    if (_economy.CarriedAmount(unit.Id) == 0)
                                    {
                                        return OrderStatus.Done;
                                    }

                                    state.Finishing = true;
                                    state.Enter(Phase.ToDropOff);
                                    continue;
                                }

                                state.Retarget(next);
                                continue;
                            }

                            if (_economy.CarriedAmount(unit.Id) >= worker.Carry)
                            {
                                state.Enter(Phase.ToDropOff);
                                continue;
                            }

                            var walk = GroundPath.Approach(game, unit, ref state.Path, GroundPath.Beside(game, site.Cell, 1, 1));
                            if (walk == WalkResult.Blocked)
                            {
                                return OrderStatus.Failed;
                            }

                            if (walk == WalkResult.Arrived)
                            {
                                state.Enter(Phase.Mining);
                            }

                            return OrderStatus.Running;
                        }

                    case Phase.Mining:
                        {
                            if (!game.TryFindSite(state.SiteId, out var site) || site.Depleted)
                            {
                                state.Enter(Phase.ToSite);
                                continue;
                            }

                            state.Ticks++;
                            if (state.Ticks < FixedStep.TicksFor(worker.GatherSeconds, game.Content.Rules.TicksPerSecond))
                            {
                                return OrderStatus.Running;
                            }

                            var room = worker.Carry - _economy.CarriedAmount(unit.Id);
                            var taken = game.TakeFromSite(site.Id, room);
                            _economy.Load(unit, site.ResourceId, taken);
                            state.Enter(Phase.ToDropOff);
                            return OrderStatus.Running;
                        }

                    default:
                        {
                            var dropOff = _economy.FindDropOff(game, unit);
                            if (dropOff == null)
                            {
                                return OrderStatus.Failed;
                            }

                            if (state.DropOffId != dropOff.Id)
                            {
                                state.DropOffId = dropOff.Id;
                                state.Path = null;
                            }

                            var walk = GroundPath.Approach(
                                game, unit, ref state.Path, GroundPath.Beside(game, dropOff.Cell, dropOff.Spec.Width, dropOff.Spec.Height));
                            if (walk == WalkResult.Blocked)
                            {
                                return OrderStatus.Failed;
                            }

                            if (walk == WalkResult.Moving)
                            {
                                return OrderStatus.Running;
                            }

                            _economy.Deliver(game, unit, dropOff);
                            if (state.Finishing)
                            {
                                return OrderStatus.Done;
                            }

                            state.Enter(Phase.ToSite);
                            return OrderStatus.Running;
                        }
                }
            }

            return OrderStatus.Running;
        }

        private sealed class State
        {
            public List<Cell> Path;

            public State(ResourceSite site)
            {
                Retarget(site);
            }

            public Phase Phase { get; set; }

            public int SiteId { get; private set; }

            public Cell SiteCell { get; private set; }

            public string ResourceId { get; private set; }

            public int DropOffId { get; set; }

            public int Ticks { get; set; }

            public bool Finishing { get; set; }

            public void Retarget(ResourceSite site)
            {
                SiteId = site.Id;
                SiteCell = site.Cell;
                ResourceId = site.ResourceId;
                Path = null;
            }

            public void Enter(Phase phase)
            {
                Phase = phase;
                Path = null;
                Ticks = 0;
                DropOffId = 0;
            }
        }
    }
}
