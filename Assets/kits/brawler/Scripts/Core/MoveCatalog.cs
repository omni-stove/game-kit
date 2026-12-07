using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    // 技は Id で引き、どの入力でどの技を出すかも Id で持つ。つながりの誤り (無い Id・輪) は、当ててから止まるのではなく読み込みで断る。
    public sealed class MoveCatalog
    {
        public const string DefaultLightId = "jab1";
        public const string DefaultJumpAttackId = "jumpKick";
        public const string DefaultDashAttackId = "dashAttack";
        public const string DefaultGrabId = "throw";
        public const string DefaultSpecialId = "special";

        private readonly IdTable<MoveSpec> _moves;

        public MoveCatalog(
            IEnumerable<MoveSpec> moves,
            string light = DefaultLightId,
            string jumpAttack = DefaultJumpAttackId,
            string dashAttack = DefaultDashAttackId,
            string grab = DefaultGrabId,
            string special = DefaultSpecialId)
        {
            if (moves == null)
            {
                throw new ArgumentNullException(nameof(moves));
            }

            // 空でも断らないのは、技が無ければ下の始まりの技の検査が、どの始まりの技が無いかを示して断るため。
            _moves = new IdTable<MoveSpec>(new List<MoveSpec>(moves), m => m.Id, nameof(moves), true);
            Light = Starter(light, nameof(light), false);
            JumpAttack = Starter(jumpAttack, nameof(jumpAttack), false);
            DashAttack = Starter(dashAttack, nameof(dashAttack), false);
            Grab = Starter(grab, nameof(grab), true);
            Special = Starter(special, nameof(special), false);

            foreach (var move in _moves.Items)
            {
                var problem = ChainProblem(move);
                if (problem != null)
                {
                    throw new ArgumentException(problem, nameof(moves));
                }
            }
        }

        public static MoveCatalog Default { get; } = new MoveCatalog(new[]
        {
            new MoveSpec("jab1", 4, 2, 8, 0.55f, 1f, 0.6f, 0.4f, 4, hitstun: 18, knockback: 0.5f, next: "jab2"),
            new MoveSpec("jab2", 4, 2, 9, 0.55f, 1f, 0.6f, 0.4f, 5, hitstun: 18, knockback: 0.5f, next: "jab3"),
            new MoveSpec("jab3", 6, 3, 16, 0.6f, 0.9f, 0.8f, 0.5f, 9, knockback: 4f, launch: 3f, knockdown: true, hitStop: HitStopSpec.HeavyId),
            new MoveSpec("jumpKick", 3, 8, 4, 0.45f, 0.4f, 0.7f, 0.6f, 8, knockback: 2f, launch: 2f, knockdown: true, hitStop: HitStopSpec.MediumId),
            new MoveSpec("dashAttack", 5, 6, 14, 0.6f, 0.6f, 0.8f, 0.8f, 10, knockback: 5f, launch: 2.5f, knockdown: true, hitStop: HitStopSpec.HeavyId, advance: 5f),
            new MoveSpec("throw", 8, 1, 18, 0.5f, 0.5f, 0.6f, 1f, 12, knockback: 5f, launch: 3f, knockdown: true, hitStop: HitStopSpec.HeavyId, grab: true),
            new MoveSpec("special", 3, 6, 20, 0f, 0f, 2.4f, 1.8f, 10, knockback: 4f, launch: 3f, knockdown: true, hitStop: HitStopSpec.HeavyId, healthCost: 8, invincible: 9),
        });

        public IReadOnlyList<MoveSpec> Moves => _moves.Items;

        public MoveSpec Light { get; }

        public MoveSpec JumpAttack { get; }

        public MoveSpec DashAttack { get; }

        public MoveSpec Grab { get; }

        public MoveSpec Special { get; }

        public MoveSpec Find(string id)
        {
            return _moves.TryFind(id, out var move) ? move : null;
        }

        public IReadOnlyList<MoveSpec> ChainFrom(MoveSpec first)
        {
            var chain = new List<MoveSpec>();
            for (var move = first; move != null; move = Find(move.Next))
            {
                chain.Add(move);
            }

            return chain;
        }

        private MoveSpec Starter(string id, string paramName, bool grab)
        {
            var move = Find(id);
            if (move == null)
            {
                throw new ArgumentException(paramName + " names the move '" + id + "', which is not among the moves", paramName);
            }

            if (move.Grab != grab)
            {
                throw new ArgumentException(
                    paramName + " names the move '" + id + "', which " + (grab ? "is not a grab" : "is a grab and only the grab starter may use it"), paramName);
            }

            return move;
        }

        private string ChainProblem(MoveSpec first)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal) { first.Id };
            for (var move = first; move.Next != null;)
            {
                var next = Find(move.Next);
                if (next == null)
                {
                    return "move '" + move.Id + "' chains into '" + move.Next + "', which is not among the moves";
                }

                if (next.Grab)
                {
                    return "move '" + move.Id + "' chains into the grab '" + next.Id + "'";
                }

                // つながりが輪になると弱攻撃を押し続けるだけで倒れずに当たり続けるため、断る。
                if (!seen.Add(next.Id))
                {
                    return "move '" + first.Id + "' chains back into '" + next.Id + "'";
                }

                move = next;
            }

            return null;
        }
    }
}
