namespace GameKit.Core
{
    public sealed class StoryCommand
    {
        public StoryCommand(string type, object data = null, string label = null)
        {
            Type = SpecLists.Id(type, nameof(type));
            Data = data;
            Label = SpecGuard.ReferenceId(label);
        }

        // StoryCommandSet に登録した命令の種類の Id
        public string Type { get; }

        // 中身の型は命令の種類ごとに違うので、object で持ち、実行と検査のときに種類が自分の型へ戻す。
        public object Data { get; }

        // 空なら飛び先にならない。
        public string Label { get; }
    }
}
