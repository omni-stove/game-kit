using System;
using System.Numerics;
using GameKit.Core;

namespace Arena.Core
{
    // 機体 1 体の思考。木は core の LockOnBrain が回し、ここは試合を GameLockOnView で見せて、出た意図を毎フレームの InputFrame に直す。
    public sealed class Brain
    {
        private readonly Game _game;
        private readonly Robot _robot;
        private readonly LockOnBrain _brain;

        // 同じ種・同じ試合の進みなら同じ入力を返す。揺らぎ (横へ回る向きと長さ・木の Wait の randomSeconds) は種から引くため。
        public Brain(Game game, int robotId, int seed)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            _robot = game.RobotOf(robotId);
            View = new GameLockOnView(game, robotId);
            _brain = new LockOnBrain(View, game.Content.BehaviorOf(game.RobotSpecOf(robotId).Id), seed, GameLockOnView.WeaponSlotIds);
        }

        // behaviors.json の木を確かめる語彙。枠の名前は parts.json と同じ綴りにそろえる。
        public static BehaviorVocabulary Vocabulary { get; } = LockOnBrain.VocabularyOf(GameLockOnView.WeaponSlotIds);

        public GameLockOnView View { get; }

        public BehaviorTree Tree => _brain.Tree;

        public int RobotId => _robot.Id;

        // 相手にする敵。狙える敵が残っていなければ null。
        public Robot Opponent => _brain.TryGetFocus(out var focus) ? _game.RobotOf(focus.Id) : null;

        public static void Check(BehaviorTreeSpec tree) => Vocabulary.Check(tree);

        // 試合が進んでいない間と倒れた後は何もしない入力を返し、木も回さない。
        public InputFrame Think(float deltaSeconds)
        {
            var intent = _brain.Think(deltaSeconds);
            var fires = GameLockOnView.TryGetSlot(intent.FireSlotId, out var fire);
            return new InputFrame(
                StickOf(intent.Move),
                intent.Jump,
                intent.Dash,
                fires && fire == PartSlot.Gun,
                fires && fire == PartSlot.Bomb,
                fires && fire == PartSlot.Pod);
        }

        // Robot はスティックの上を機体の向き、右を機体の右として世界の向きに直すので、その逆に直す。
        private Vector2 StickOf(Vector3 world)
        {
            var facing = _robot.Facing;
            var right = new Vector3(facing.Z, 0f, -facing.X);
            return new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, facing));
        }
    }
}
