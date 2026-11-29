namespace GameKit.Core
{
    public sealed class TouchButtonSpec
    {
        public const float DefaultRadius = 0.07f;

        public TouchButtonSpec(string id, string action, float x, float y, float radius = DefaultRadius, string controlPath = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Action = SpecLists.Id(action, nameof(action));
            Area = new TouchArea(x, y, radius);
            ControlPath = TouchControlPath.Optional(controlPath, nameof(controlPath));
        }

        public string Id { get; }

        public string Action { get; }

        public TouchArea Area { get; }

        // 空なら Action の割り当てからパッドのボタンを探す。
        public string ControlPath { get; }
    }
}
