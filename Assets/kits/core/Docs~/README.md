# Game Kit の分野ごとの型の一覧

`com.omnistove.game-kit` が持つ型を、分野ごとのファイルに分けて並べる。パッケージの入口は [../README.md](../README.md)。
`Docs~` は名前が `~` で終わるので Unity は取り込まず、`.meta` も要らない。

## 分野

| 分野 | アセンブリ | 中身 |
| --- | --- | --- |
| [Json](Json.md) | `GameKit.Core` | JSON の読み書き |
| [Tuning](Tuning.md) | `GameKit.Core` | 調整値のファイルの読み取りと値の確かめ |
| [Time](Time.md) | `GameKit.Core` | 時間の速さの調停・一時停止・フォトモード |
| [Input](Input.md) | `GameKit.Core`・`GameKit.Runtime` | 入力機器と操作の値、キーの割り当て直し、ゲームパッドの配置、押し続けの切り替え |
| [Save](Save.md) | `GameKit.Core`・`GameKit.Runtime` | セーブの保存先と、手元のファイル・クラウドセーブとの同期 |
| [Services](Services.md) | `GameKit.Core` | アカウント・クラウドセーブ・コスメ・リーダーボードの値と判定 |
| [Replay](Replay.md) | `GameKit.Core` | リプレイのファイルの読み書き |
| [Playlist](Playlist.md) | `GameKit.Core` | 試合の順番の回し方 |
| [Chat](Chat.md) | `GameKit.Core` | 文字のチャットの受け付けと言葉の絞り込み |
| [Match](Match.md) | `GameKit.Core` | チーム・参加者・出現地点、モードの進行と勝ち負け、スコアボード、チームの色 |
| [Online](Online.md) | `GameKit.Core` | マップの投票・参加・ロビー・サーバーの運用・予測・腕前の評価 |
| [Items](Items.md) | `GameKit.Core` | 持ち物・手に持つ物・ドロップ・保管庫 |
| [Markers](Markers.md) | `GameKit.Core` | ピン・ミニマップ・ネームプレート |
| [Hud](Hud.md) | `GameKit.Core` | HUD の数字の書式 |
| [Client](Client.md) | `GameKit.Core` | 手元の機械の種類とビルドの設定 |
| [Character](Character.md) | `GameKit.Core` | 体力・スタミナ・エモート・掛け声 |
| [Party](Party.md) | `GameKit.Core` | パーティーの集まりと状態 |
| [Progression](Progression.md) | `GameKit.Core` | 経験値・レベル・解放・実績とプロフィールの保存 |
| [Spectate](Spectate.md) | `GameKit.Core` | 観戦で見る味方の選び方 |
| [Telemetry](Telemetry.md) | `GameKit.Core` | テレメトリーと運用のイベントログ |
| [Economy](Economy.md) | `GameKit.Core` | ラウンドの所持金と買い物 |
| [Pickups](Pickups.md) | `GameKit.Core` | 拾い物の出直しと拾える陣営 |
| [Quest](Quest.md) | `GameKit.Core` | クエストと進み具合、物語のフラグとその保存 |
| [Dialogue](Dialogue.md) | `GameKit.Core` | 節と選択肢で分かれる会話と、それを進める役 |
| [World](World.md) | `GameKit.World` | 地形の当たり・マップのファイル・カプセルの移動 |
| [Navigation](Navigation.md) | `GameKit.Navigation` | 経路の口と NavMesh の上の経路探索 |
| [Net](Net.md) | `GameKit.Net` | 試合の通信の口と UDP の実装、メッセージの読み書き |

分野の名前は `Scripts/Core` のフォルダーに合わせる。`Json`・`Tuning`・`Time`・`Hud`・`Client`・`Character` は `Scripts/Core` の直下のファイルをまとめた分野で、`Net` は `Scripts/Net`、`Input` と `Save` の `GameKit.Runtime` の型は `Scripts/Runtime` にある。

## 境界のテスト

どの型がどのアセンブリ・名前空間にあって公開されているかは、次の 3 つのテストが確かめる。どれも `partial` のクラスで、分野ごとのファイルが型の配列を持ち、本体がそれをリフレクションで全部集めて `TestCaseSource` に渡す。

| テスト | 分野のファイル | 分野のファイルが持つもの | 確かめること |
| --- | --- | --- | --- |
| `GenreNeutralTypesTests` | `Tests/EditMode/Core/GenreNeutralTypesTests.<分野>.cs` | `internal static readonly Type[] <分野>Types` | シューターから移した型が `GameKit.Core` のアセンブリと名前空間にあって公開されている。分野のファイルをまたいで同じ型を 2 回挙げていない |
| `GameKitBoundaryTests` | `Tests/EditMode/Core/GameKitBoundaryTests.<分野>.cs` | `internal static readonly KitArea <分野>Area` (名前空間、その名前空間にある型、ゲームが使う公開の型) | 型が期待する `GameKit.*` の名前空間にある。ゲームが使う型が公開されている |
| `GameKitRuntimeBoundaryTests` | `Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.<分野>.cs` | `internal static readonly Type[] <分野>Types` | 型が `GameKit.Runtime` のアセンブリと名前空間にあって公開されている |

フィールドはリフレクションでしか読まないので、`private` にすると dotnet のビルドで未使用の警告 (警告はエラー扱い) になる。`internal` にする。

## 分野を足す手順

ここでは新しい分野を `Foo` とする。

1. 型のソースを `Scripts/Core/Foo/` に置く (`GameKit.Core` に入る)。
2. `Docs~/Foo.md` を作る。ほかの分野のファイルに倣い、見出しの下にアセンブリと名前空間・ソースの場所・その分野の境界のテストのファイルを書き、型をまとまりごとの表に並べる。
3. 上の「分野」の表に `Foo` の行を足す。`../README.md` の表の、その型のアセンブリの行にも `Docs~/Foo.md` へのリンクを足す。
4. 境界のテストの分野のファイルを足す。本体のファイル (`GenreNeutralTypesTests.cs` など) には手を入れない。
   - ほかのジャンルのキットから移した型、またはジャンルによらない型なら `Tests/EditMode/Core/GenreNeutralTypesTests.Foo.cs`:

     ```csharp
     using System;

     namespace GameKit.Core.Tests
     {
         public sealed partial class GenreNeutralTypesTests
         {
             internal static readonly Type[] FooTypes =
             {
                 typeof(FooSpec),
             };
         }
     }
     ```

   - 名前空間とゲームに見せる公開の型を確かめるなら `Tests/EditMode/Core/GameKitBoundaryTests.Foo.cs`。ゲームに見せる型が無ければ 3 つ目の引数を `Array.Empty<Type>()` にする:

     ```csharp
     namespace GameKit.Core.Tests
     {
         public sealed partial class GameKitBoundaryTests
         {
             internal static readonly KitArea FooArea = new KitArea(
                 "GameKit.Core",
                 new[]
                 {
                     typeof(FooSpec),
                 },
                 new[]
                 {
                     typeof(FooSpec),
                 });
         }
     }
     ```

   - `GameKit.Runtime` の型なら `Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.Foo.cs` に `internal static readonly Type[] FooTypes` を置く。
5. 既にある分野に型を足すだけなら、1 と 4 で新しいファイルを作る代わりにその分野のファイルに足し、`Docs~/<分野>.md` の表にも足す。
6. 同じ型を 2 つの分野のファイルに挙げない。`GenreNeutralTypesTests.AreaFilesListEachMovedTypeOnce` が落ちる。

`Tests/EditMode/Core` の下のファイルは `dotnet/GameKit.Core.Tests` からもビルドされるので、`dotnet test dotnet/GameKit.Core.Tests` でも同じテストが走る。`.cs` の `.meta` は CI が作る。
