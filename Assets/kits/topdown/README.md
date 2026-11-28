# Top-Down Action Kit (`com.omnistove.game-kit.topdown`)

見下ろし型アクションのキット。Game Kit (`com.omnistove.game-kit`) の上に、上から見るカメラ、平面での移動と回避、近接の振り、
ビヘイビアツリーで動く敵、部屋を順に片付けると勝つモードを持つ。依存するのは core だけ。

## 入っているもの

| アセンブリ | ソース | 中身 |
| --- | --- | --- |
| `TopDown.Core` | `Scripts/Core` | 進行 (`TopDownGame`)・調整値と JSON の読み取り・部屋の当たり・敵の動きのキー。Unity に依存しない (`noEngineReferences`)。`dotnet/TopDown.Core` で同じソースをビルドする |
| `TopDown.Runtime` | `Scripts/Runtime` | ブートストラップ (`TopDownBootstrap`)・入力・見た目 (`TopDownStage`)・音 |
| `TopDown.Editor` | `Scripts/Editor` | シーンの組み立て (`TopDownSceneBuilder`) |

進行は core の型で組む。

- 移動と回避は `CapsuleMover` (`GameKit.World`) で動かし、床・壁・扉は `BvhWorldCollision` の当たりにする。扉は扉ごとの組 (group) にし、部屋を片付けると `SetGroupEnabled` で開ける。
- プレイヤーと敵の体力は `Health`、回避と振りのスタミナは `StaminaMeter` (動きのキーは `dodge`・`attack`)、毒などは `StatusEffects`。
- 回避と振りは `AbilitySlot` で回数・溜め・待ちを数える。回避は回数を持ち時間で戻る。振りは溜めの後に当たりを決める。
- 敵は 1 体ずつ `BehaviorTree` を持つ。木は「どちらへどれだけの速さで動くか」「振り始めるか」だけを決め、動かすのは毎フレームの `TopDownGame.Step`。
- 勝ち負けは `ModeSession`。部屋を片付けるたびに 1 点入り、部屋の数に届くと勝ち。体力が尽きるか時間切れで負け。

進行は画面の文も UI の型も持たない。ゲームは `TopDownBootstrap.GameStarted` で `TopDownGame` を受け取り、そのイベント (`RoomCleared`・`EnemyKilled`・`Ended` など) と状態から自分の UI を作る。キットが出すのはログ (`TopDownLog`) だけ。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.topdown": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/topdown#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Top Down > Build Scene` で、空のシーンに光・カメラ・ブートストラップ・部屋を組み、`Assets/TopDown/Scenes/TopDown.unity` に保存する。
   コマンドラインからは `-batchmode -quit -executeMethod TopDown.Editor.TopDownSceneBuilder.Build` で組み、保存先を `-topDownScenePath Assets/....unity` で替えられる。
2. Play して、移動 (WASD・左スティック)・回避 (Space・South)・振り (J・左クリック・West) で敵を倒す。部屋の敵を全部倒すと奥の扉が開く。最後の部屋を片付けると勝ち。
3. 勝ち負けが決まったら Enter (Start) でもう一度遊ぶ。

## 差し替える

調整値・敵・動き・部屋の並びは `Resources/TopDown/` の JSON にある。どれも書かなかった項目はコードの既定値を使い、読めないファイルはそのファイルだけ既定値に戻してエラーをログに出す。ファイルをまたぐ参照 (部屋の敵の種類・種類の動き) が合わなければ全部を既定値に戻す。

| ファイル | 中身 | 読む型 |
| --- | --- | --- |
| `tuning.json` | プレイヤーの大きさ・速さ・体力・回避・振り・制限時間・カメラの位置 | `TopDownSpecJson` |
| `stamina.json` | スタミナの量と戻り方、回避 (`dodgeCost`)・振り (`attackCost`) の消費 | core の `StaminaJson` |
| `enemies.json` | 敵の種類 (`id`)。体力・大きさ・速さ・振り・状態異常と、動きの木 (`behaviorId`、省けば `id`)・見た目のキー (`visualId`)・名前のキー (`nameKey`) | `TopDownEnemyJson` |
| `behaviors.json` | 敵の動きの木 | core の `BehaviorTreeJson` |
| `rooms.json` | 部屋の並び (`id`・`width`・`length`・`enemies`)・プレイヤーの生まれる位置・扉と壁の大きさ | `TopDownLayoutJson` |
| `input.json` | 入力の割り当て (Input System の `.inputactions` と同じ形) | `TopDownControls` |

部屋は書いた順に奥 (+z) へ隙間なく並び、となり合う部屋の間の壁の真ん中に扉が 1 つ開く。床の上の位置は部屋の中心から `[x, z]` で書く。

動きの木で使える条件と行動 (`TopDownBrain`):

| キー | 種類 | 引数 | 意味 |
| --- | --- | --- | --- |
| `targetWithin` | 条件 | `distance` | プレイヤーが水平の距離 `distance` 以内にいる |
| `attackReady` | 条件 | | 振れる (溜め中でも待ち中でもない) |
| `healthBelow` | 条件 | `fraction` | 体力が最大の `fraction` (0〜1) より少ない |
| `chase` | 行動 | `stopDistance` | プレイヤーへ向かう。`stopDistance` 以内なら止まる |
| `attack` | 行動 | | 振る。溜めの間は走り続け、振り終えると成功 |
| `lunge` | 行動 | `speed`・`seconds` | プレイヤーへ向けて踏み込む |
| `retreat` | 行動 | `speed`・`seconds` | プレイヤーから離れる |
| `hold` | 行動 | | 止まる |

知らないキー・引数や、数でない・正でない引数は読んだ時点で断る。

見た目と音はブートストラップの欄 (`TopDownLook`・`TopDownSounds`) に入れると差し替わる。床・壁・扉は中心を原点にした 1 x 1 x 1 の箱として作り、部屋の大きさに伸ばす。プレイヤーと敵は足元を原点にする。敵は `visualId` ごとに差し替えられ、無ければ欄 `Enemy`、それも空ならコードで仮の形を作る。音は空なら鳴らさない。部屋や敵の数を変えたらシーンを組み直す (組み直さなくても、Play の間だけ見た目を作り直して遊べる)。

## core に足りないもの

core の型で足りず、topdown でシューター (や core の Minimal サンプル) と同じものを書き直した箇所。core に移せば、どちらのキットからも消せる。

| 足りないもの | topdown で書いたもの | シューターなどの同じもの |
| --- | --- | --- |
| 1 人で遊ぶ陣営の分け方 (`ITeamLayout`) | `TopDownSoloLayout` | `Shooter.Core.SingleTeam`・Minimal の `SoloLayout` |
| 決まった距離を決まった秒で進む回避の動き | `TopDownGame` の回避 (`AbilitySlot` と残り秒) | `Shooter.Core.DodgeMotion` (`MotorSpec` に結び付いていて使えない) |
| 前方の扇と届く距離で当たりを決める近接の判定 | `TopDownMelee` | `Shooter.Core.MeleeJudge` (`MeleeSpec` に結び付いていて使えない) |
| `StatusEffectSpec` を JSON から読む型 | `TopDownJsonParts.ReadStatusEffect` | `Shooter.Core.WeaponSpecJson` の状態異常の読み取り |
| `AbilitySpec` を JSON から読む型 | `TopDownSpecJson` の `dodge*` の項目・`TopDownAttackSpec` | `Shooter.Core.DeployCatalogJson`・`GrappleJson` |
| `StatusEffects.Tick` の刻みを `Health` に当てる受け手 | `TopDownGame` の状態異常の刻み | シューターの `StatusEffectReceiver` |
| 床の上の点 (`[x, z]`) の一覧を JSON から読む型 | `TopDownJsonParts.ToPoint` | Minimal の `MinimalSpecJson` の的の位置 |
| 差し替えの参照が空のときの仮の形と色 (Collider を付けない箱と円柱・保存しない仮の材質) | `TopDownShapes`・`TopDownTint` | Minimal の `MinimalShapes`・`MinimalTint` |
| `UnityEngine.Vector3` と `System.Numerics.Vector3` の変換 | `TopDownStage.ToUnity`・`ToNumerics` | Minimal の `MinimalStage.ToUnity`・シューターの各所 |
| Input Actions の JSON を読み、形の誤りを 1 つの例外にそろえる手順 | `TopDownControls.Parse` | Minimal の `MinimalControls.Parse` |
| シーンの組み立ての保存先の引数を読み、Assets の外を断る手順 | `TopDownSceneBuilder.ResolveScenePath`・`ValidateScenePath` | Minimal の `MinimalSceneBuilder` |

書き直してはいないが、core に無いので topdown が避けた・自前で持ったもの:

- `StaminaJson` は文書の最上位しか読めず、調整値の JSON の中の入れ子の object から読めない。そのためスタミナだけ `stamina.json` に分けている。
- `BehaviorTree` は扱い手のキーの書き忘れは作るときに断るが、節の引数の名前と値の型は動かして初めて断る。topdown は `TopDownBrain.Check` で読んだ時点に断る。
- `CapsuleMover` は世界の当たりとしか当たらず、キャラクターどうしの重なりを解く型が無い。topdown は敵を押し出して重ならないようにする (`TopDownGame` の `Separate`)。

## 確かめる

- `dotnet test dotnet/TopDown.Core.Tests` (Unity 抜きで `Tests/EditMode/Core` を回す)。
- Unity の Test Runner の EditMode で `TopDown.Core.Tests`・`TopDown.Tests` と、core の `KitLayoutTests` (キットの並び・依存・この README の節を確かめる)。
