using Rpg.Core;

namespace Rpg.Runtime
{
    // 1 フレーム分のフィールドの操作。入力機器から読まずに作れるのは、EditMode のテストからも Play と同じ手順で進めるため。
    public readonly struct FieldInput
    {
        public FieldInput(FieldDirection? move, bool confirm)
        {
            Move = move;
            Confirm = confirm;
        }

        public static FieldInput None => default;

        // 押し続けている向き。押していなければ null
        public FieldDirection? Move { get; }

        // このフレームに押したか。話しかける・調べる・台詞を送るに使う。
        public bool Confirm { get; }

        public static FieldInput Walk(FieldDirection direction) => new FieldInput(direction, false);

        public static FieldInput Press() => new FieldInput(null, true);
    }
}
