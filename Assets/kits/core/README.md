# Game Kit (`com.omnistove.game-kit`)

ジャンルによらず、どのゲームでも使う土台だけを持つ UPM パッケージ。
ジャンルごとのゲームの進行は `com.omnistove.game-kit.<ジャンル>` (`Assets/kits/<ジャンル>`。今はシューターの `shooter`) が持ち、このパッケージに依存する。

## 入っているもの

型は README に並べず、アセンブリのソースを正本とする。

| アセンブリ | ソース |
| --- | --- |
| `GameKit.Core` | `Scripts/Core` (下の `World`・`Navigation` を除く) |
| `GameKit.World` | `Scripts/Core/World` |
| `GameKit.Navigation` | `Scripts/Core/Navigation` |
| `GameKit.Net` | `Scripts/Net` |
| `GameKit.Runtime` | `Scripts/Runtime` |

`GameKit.Runtime` のほかは Unity に依存しない (`noEngineReferences`)。専用サーバーは `dotnet/GameKit.Core`・`dotnet/GameKit.Net` で同じソースをビルドする。`GameKit.Net` の UDP は LiteNetLib を使うので、`Assets/Plugins/LiteNetLib` を入れる。

## 決まり

- ゲームのアセンブリ (`Shooter.*` など) を参照しない。`InternalsVisibleTo` でゲームのアセンブリに中身を見せない。ゲームが使うものは公開の API にする。
- 決まりは `Tests/EditMode/Core/GameKitBoundaryTests.cs`・`Tests/EditMode/Core/GenreNeutralTypesTests.cs`・`Tests/EditMode/Core/KitLayoutTests.cs`・`Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.cs` が確かめる。確かめる型は分野ごとの `partial` のファイル (`GameKitBoundaryTests.<分野>.cs` など) に置く。

## 導入

`Packages/manifest.json` の `dependencies` に、ゲームのキットより先に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
```

`GameKit.Runtime` が Input System を使うので、`com.unity.inputsystem` を依存に持つ。

## サンプル `Minimal`

ジャンルのキットを入れずに core だけで動く最小のゲーム。Package Manager の Game Kit の Samples から取り込む (このリポジトリでは `Assets/Samples/GameKitMinimal/` で、中身は `Assets/kits/core/Samples~/Minimal`)。

1. `Tools > Game Kit > Minimal Sample > Build Scene` で、空のシーンに床・プレイヤーのカプセル・的を組み、サンプルの `Scenes/Minimal.unity` に保存する。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build` で組み、保存先を `-minimalScenePath Assets/....unity` で替えられる。
2. Play して、移動 (WASD・左スティック)・ジャンプ (Space)・攻撃 (J) で的を壊す。決めた数を壊すと勝ち、時間切れか落ちすぎると負け。Enter でもう一度遊ぶ。
3. L で言語 (ja・en) を切り替え、R で攻撃のキーを選び直し、Backspace で割り当てを戻し、M で音のミュートを切り替える。言語・割り当て・音量は PlayerPrefs (`GameKit.Minimal.Language`・`GameKit.Minimal.InputBindingOverrides`・`GameKit.Minimal.VolumeSettings`) に、遊んだ記録は `persistentDataPath/GameKitMinimal` に保存し、次に起動したときに読む。

調整値・入力の割り当て・文は、サンプルの `Resources/GameKitMinimal/` の JSON (`tuning.json`・`input.json`・`Localization/<言語>/`) にある。的の数や陣営を変えたらシーンを組み直す (組み直さなくても、Play の間だけ見た目を作り直して遊べる)。見た目はブートストラップの欄に床・プレイヤー・的・味方の的のプレハブと材質を入れると差し替わり、空ならコードで仮の形を作る。差し替えのプレハブは足元を原点にする。

サンプルは core の次の機能をつないでいる。どの JSON もブートストラップの欄で差し替えられ、空なら `Resources/GameKitMinimal/` から読み、読めなければ既定値で続けて誤りをログに出す。

| 機能 | サンプルでの使い方 | データ |
| --- | --- | --- |
| 音量の設定 (`VolumeSettings`・`VolumeSettingsStore`・`VolumeApplier`) | 起動時に保存を読んで適用し、M (パッドは右スティック押し込み) で全体のミュートを切り替えて保存する。`VolumeApplier` の AudioMixer が空なら `AudioListener.volume` にかける | `volume.json` (保存が無いときの既定。保存と同じ形) |
| ボタン表示 (`ButtonGlyphResolver`・`LastUsedInputDevice`) | HUD の操作の案内を、最後に触った機器 (キーボードかパッド) の表示のキーで出す。キーは文の表 (`minimal.glyph.*`) で文にし、表に無いキーへ選び直したときは Input System の割り当ての名前を出す | `button-glyphs.json` |
| クールダウン (`CooldownCharges`) | 攻撃に回数と待ち時間を付ける。HUD に残りの回数を出す | `tuning.json` の `attackMaxCharges`・`attackChargeSeconds`・`attackCooldownSeconds` |
| ヒットストップ (`HitStop` と `TimeScaleArbitration`) | 的に当てたときと壊したときに、強さの Id で一瞬止める。止める秒数は実時間で数える | `hit-stop.json`、`tuning.json` の `hitStopStrengthId`・`breakHitStopStrengthId` |
| 陣営 (`FactionTable`) | プレイヤーと的に陣営を付け、プレイヤーの敵の的にだけ攻撃が当たる。味方の的は色を変えた形で出し、当てても壊れない | `factions.json`、`tuning.json` の `playerFactionId`・`targetFactionIds` |
| ステータス補正 (`StatSheet`) | 移動とジャンプの速さを、`moveSpeed`・`jumpSpeed` を基礎に補正をかけた値で出す | `tuning.json` の `playerModifiers` (`statId` は `minimal.moveSpeed`・`minimal.jumpSpeed`、`kind` は `Flat`・`PercentAdd`・`Multiply`、`durationSeconds` を省くと外れない) |
| シーン切り替え (`SceneTransitionDriver`・`ILoadingScreen`) | Enter のもう一度遊ぶで、暗転・読み込み・明転を通す。`restartSceneId` のシーンが今のシーンなら読み込まずにゲームを作り直す。ロード画面はブートストラップの欄に `ILoadingScreen` を入れると差し替わり、空ならコードで仮の暗転 (`MinimalFade`) を作る | `scene-transition.json`、`tuning.json` の `restartSceneId` |

`playerModifiers` に、たとえば `{ "statId": "minimal.moveSpeed", "sourceId": "boots", "kind": "PercentAdd", "value": 0.2 }` を書くと移動が 2 割速くなる。別のシーンへ移るときは、シーンを替えても残る `SceneTransitionRunner` を使う (サンプルのやり直しは今のシーンだけを扱い、ほかのシーンの Id は断ってその場で始め直す)。
