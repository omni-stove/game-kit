namespace GameKit.Core
{
    // FastNoiseLite は Distance 以上かどうかで距離の平方根を取るので、並びを元と同じに保つ。
    public enum NoiseCellularReturn
    {
        CellValue,
        Distance,
        Distance2,
        Distance2Add,
        Distance2Sub,
        Distance2Mul,
        Distance2Div,
    }
}
