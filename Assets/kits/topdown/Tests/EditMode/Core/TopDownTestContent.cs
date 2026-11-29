using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace TopDown.Core.Tests
{
    // 進行のテストで使う小さな内容。敵の動きを決まったものにするため、何もしない木と、間を置いて振るだけの木を持つ。
    public static class TopDownTestContent
    {
        public const string IdleTree = "idle";
        public const string BiterTree = "biter";
        public const string DummyKind = "dummy";
        public const string BiterKind = "biter";

        public const float RoomWidth = 14f;
        public const float RoomLength = 14f;

        public static readonly Vector2 Spawn = new Vector2(0f, -5f);

        public static BehaviorTreeSpec Idle { get; } = new BehaviorTreeSpec(IdleTree, BehaviorNodeSpec.Action(TopDownBrain.Hold));

        // 振れるようになるたびに振る。刻みは既定 (10 回/秒) なので、最初の振りは 0.1 秒で出る。
        public static BehaviorTreeSpec Biter { get; } = new BehaviorTreeSpec(
            BiterTree,
            BehaviorNodeSpec.Sequence(new[] { BehaviorNodeSpec.Condition(TopDownBrain.AttackReady), BehaviorNodeSpec.Action(TopDownBrain.Attack) }));

        public static TopDownEnemySpec Dummy(int maxHealth = 30)
        {
            return new TopDownEnemySpec(DummyKind, IdleTree, maxHealth: maxHealth, attack: new TopDownAttackSpec(1f, 90f, 5, 0.2f, 1f));
        }

        // どこにいても届く溜めの無い振り。回避の間に当たらないことを、位置によらず確かめるため。
        public static TopDownEnemySpec BiterSpec(int damage, float cooldownSeconds = 1f, StatusEffectSpec statusEffect = null)
        {
            return new TopDownEnemySpec(
                BiterKind, BiterTree, attack: new TopDownAttackSpec(10f, TopDownAttackSpec.MaxArcDegrees, damage, 0f, cooldownSeconds, statusEffect));
        }

        public static TopDownRoomSpec Room(string id, params TopDownRoomEnemy[] enemies)
        {
            return new TopDownRoomSpec(id, RoomWidth, RoomLength, enemies);
        }

        public static TopDownRoomEnemy At(string kind, float x, float z)
        {
            return new TopDownRoomEnemy(kind, new Vector2(x, z));
        }

        public static TopDownContent Make(
            IEnumerable<TopDownRoomSpec> rooms,
            IEnumerable<TopDownEnemySpec> kinds,
            TopDownSpec spec = null,
            StaminaSpec stamina = null)
        {
            var trees = new List<BehaviorTreeSpec> { Idle, Biter };
            trees.AddRange(TopDownBrain.DefaultTrees);
            return new TopDownContent(
                spec ?? TopDownSpec.Default,
                stamina ?? TopDownUses.DefaultStamina,
                new TopDownEnemyCatalog(kinds),
                trees,
                new TopDownLayoutSpec(rooms, Spawn));
        }

        public static TopDownGame Started(TopDownContent content)
        {
            var game = new TopDownGame(content);
            game.Start();
            return game;
        }

        public static void Run(TopDownGame game, TopDownInput input, float seconds, float step = 1f / 60f)
        {
            var elapsed = 0f;
            while (elapsed + 1e-6f < seconds)
            {
                var delta = System.Math.Min(step, seconds - elapsed);
                game.Step(input, delta);
                elapsed += delta;
            }
        }

        public static TopDownInput Move(float x, float z)
        {
            return new TopDownInput(new Vector2(x, z), false, false);
        }

        public const string LoneKind = "subject";
        public const float LongRoomLength = 30f;

        // 長い部屋の真ん中が z = 15 なので、プレイヤーは世界の z = 3 に立つ。
        public static readonly Vector2 LongSpawn = new Vector2(0f, -12f);

        public const float LongSpawnZ = 3f;

        // 長い部屋に敵を 1 体だけ置き、その敵の木だけを持つ内容。木の引数と種類の値が、ほかの敵や木に紛れず動きに出るようにするため。
        public static TopDownContent Lone(BehaviorTreeSpec tree, TopDownEnemySpec kind, Vector2 enemyAt, TopDownSpec spec = null, StaminaSpec stamina = null)
        {
            return new TopDownContent(
                spec ?? TopDownSpec.Default,
                stamina ?? TopDownUses.DefaultStamina,
                new TopDownEnemyCatalog(new[] { kind }),
                new[] { tree },
                new TopDownLayoutSpec(new[] { new TopDownRoomSpec("long", RoomWidth, LongRoomLength, new[] { new TopDownRoomEnemy(kind.Id, enemyAt) }) }, LongSpawn));
        }

        public static TopDownEnemySpec LoneSpec(float moveSpeed = 2f, int maxHealth = 100, TopDownAttackSpec attack = null)
        {
            return new TopDownEnemySpec(LoneKind, LoneKind, maxHealth: maxHealth, moveSpeed: moveSpeed, attack: attack ?? Anywhere(7));
        }

        // 部屋のどこにいても溜め無しで届き、一度振ると長く待つ振り。当たった回数を体力の減りから数えられるようにするため。
        public static TopDownAttackSpec Anywhere(int damage)
        {
            return new TopDownAttackSpec(40f, TopDownAttackSpec.MaxArcDegrees, damage, 0f, 10f);
        }

        public static BehaviorTreeSpec Tree(BehaviorNodeSpec root)
        {
            return new BehaviorTreeSpec(LoneKind, root);
        }

        public static BehaviorArgs Args(params KeyValuePair<string, BlackboardValue>[] args)
        {
            return new BehaviorArgs(args);
        }

        public static KeyValuePair<string, BlackboardValue> Arg(string name, float value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromFloat(value));
        }

        public static TopDownInput Swing => new TopDownInput(Vector2.Zero, false, true);
    }
}
