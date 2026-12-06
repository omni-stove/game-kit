namespace Platformer.Core
{
    public enum Tile
    {
        Empty,
        Solid,

        // 上から乗れて、下と横からはすり抜ける床。
        Platform,

        // 固い床と同じに止め、触れたことを知らせる。触れてどうなるかはゲームが決める。
        Spike,
    }
}
