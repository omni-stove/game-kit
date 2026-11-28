# Tuning

調整値のファイルの読み取りと値の確かめ。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core` の直下
- 境界のテスト: `Tests/EditMode/Core/GameKitBoundaryTests.Tuning.cs`

| まとまり | 型 |
| --- | --- |
| ファイルの読み取り | `ServerDataJson`・`SpecJsonReader` |
| 値の確かめ | `SpecGuard`・`SpecLists` |
| 読めないときの例外 | `TuningJsonException` |
