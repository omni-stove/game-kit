using System.Runtime.CompilerServices;

// Edit Mode では常駐の Update が走らないので、kit のテスト (GameKit.Runtime.Tests) が TimeScaleArbiter.Tick を直に呼び、
// テストの間に TimeScaleArbiter.ResetState で戻す。ゲームのアセンブリには見せない (GameKitRuntimeBoundaryTests)。
[assembly: InternalsVisibleTo("GameKit.Runtime.Tests")]
