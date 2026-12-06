# RPG Kit (`com.omnistove.game-kit.rpg`)

ロールプレイングゲームのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.rpg": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rpg#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Rpg > Build Scene` でシーンを組む。`Assets/Rpg/Scenes/Rpg.unity` に保存される。
   コマンドラインからは `-batchmode -quit -executeMethod Rpg.Editor.SceneBuilder.Build` で組み、保存先を `-rpgScenePath Assets/....unity` で替えられる。
2. Play するとタイトルの一覧が出る。↑ ↓ で選び、Enter で決める。初めては「はじめから」だけが出る。
3. 町を歩く: WASD か矢印キー (ゲームパッドは左スティックか十字キー) で 1 マスずつ歩く。人や看板の方を向いて Enter・Space・E (ゲームパッドは南のボタン) を押すと話しかけ、同じボタンで台詞を送る。宝箱の方を向いて押すと開ける。
4. 買い物: 道具屋に話しかけると店が開く。「買う」で品を選んで Enter を押すと買える。Esc で 1 つ前の一覧に戻り、一番上で Esc を押すと店を出る。
5. 装備: 町やフィールドで Esc を押すとメニューが開く。「装備」でスロットを選び、付ける物を選ぶ。← → で仲間を替える。
6. 宿: 宿の主人に話しかけて「泊まる」を選ぶと、仲間の HP と MP が戻る。続けて旅の記録 (セーブ) の一覧が出る。
7. 町の東の出口から草原へ、草原の東の出口から洞くつへ進む。草むらと洞くつでは魔物に出会う。
8. 戦闘: 仲間ごとに ↑ ↓ で指示を選んで Enter、相手を選んで Enter を押すと 1 ラウンドが進む。出来事を見せている間は Enter で先へ送る。指示の一覧で Esc を押すと、前の仲間の指示を選び直す。決着がついたら Enter でフィールドへ戻る。
9. 洞くつの奥の階段を下りた先で、石の番人に話しかけると戦いになる。倒すと「おわり」の画面が出て、Enter でタイトルに戻る。
10. 全滅すると「全滅」の画面が出て、Enter でタイトルに戻る。

### セーブして続きから遊ぶ

1. 宿に泊まった後か、番人の手前の光る石像に話しかけると、旅の記録の一覧が出る。↑ ↓ でスロットを選び、Enter で記録する。Esc で記録せずに閉じる。
2. Play し直すと、タイトルに「続きから」と「ロード」が出る。「続きから」で最も新しい記録から、「ロード」で選んだスロットから続ける。

## 差し替える

1. `Resources/Rpg/` の JSON を書き換える。台詞・名前・画面の文は `strings.json` に置き、ほかの JSON からはキーで引く。
2. 店・宿・戦闘・セーブ・クリアは、`field-scripts.json` のイベントに `"type": "shop"`・`"inn"`・`"battle"`・`"save"`・`"clear"` の命令を書いて呼ぶ。
3. 冒険を別のものに替えたら、`Resources/Rpg/save-slots.json` の `slotPrefix` も替える。
4. 見た目と音は、`Bootstrap`・`Adventure`・`BattleScreen`・`MenuScreen` の欄に入れる。空の欄はキットの仮の部品と形が描く。
5. `Tools > Game Kit > Rpg > Build Scene` でシーンを組み直す。

### サンプルを手本にする

キットが Packages の下に入っていて `Resources/Rpg/` を書き換えられないときは、Demo サンプルと同じようにゲームの側に JSON を置く。

1. Package Manager でこのキットの Samples から Demo を Import する。
2. `Tools > Game Kit > Rpg > Build Demo Sample Scene` でシーンを組んで Play し、タイトルと冒険がキットのものと違うことを見る。
   コマンドラインからは `-batchmode -quit -executeMethod Rpg.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-rpgDemoScenePath Assets/....unity` で替えられる。
3. サンプルの `Resources/RpgDemo/` をゲームの `Resources/` の下の別の名前のフォルダに写して書き換える。`Rpg` という名前にはしない。
4. サンプルの `Scripts/Editor/DemoSceneBuilder.cs` を写し、`ResourcesFolder` を 3 のフォルダ名に、メニューと保存先をゲームのものに替える。
5. 4 のメニューでシーンを組み直す。

## 戦闘とメニューの画面を試す

1. メニューの `Tools/Game Kit/Rpg/Build Screen Trial Scene` でシーンを組む。`Assets/Rpg/Scenes/ScreenTrial.unity` に保存される。
2. Play すると戦闘が始まる。決着の後は店のメニューが開き、メニューを閉じると次の戦闘が始まる。全滅したときは宿のメニューが開く。

## 戦闘とメニューの画面を自分のゲームに差し込む

1. `Game.Modes` に `BattleMode` と `MenuMode` を差し込み、`BattleScreen.Begin` と `MenuScreen.Begin` にそれぞれのモードを渡す。
2. 毎フレーム、今のモードの画面の `Tick` に操作を渡す。
3. 画面の見た目を替えるなら、`BattleView`・`MenuView` を継いだ部品を Prefab にし、`BattleScreen`・`MenuScreen` の View Prefab の欄に入れる。敵の絵は `BattleScreen` の Look の欄に敵の Id ごとに入れる。空の欄はキットの仮の部品と形が描く。
4. 文は Keys の欄のキーで引く。ゲームの文の表にそのキーを足し、`BattleScreen.Use(TextLookup)` と `MenuScreen.Use(TextLookup)` で表を渡す。

## フィールドだけを歩く

1. 空のシーンに GameObject を置き、`Rpg.Runtime.Bootstrap` を付けて Play する。
2. 歩き方と話しかけ方は「遊ぶ」の 3 と同じ。店・宿・戦闘・セーブ・クリアの命令は開く画面が無いので飛ばす。

## 確かめる

- `dotnet test dotnet/Rpg.Core.Tests`
- Unity の Test Runner の EditMode で `Rpg.Core.Tests`・`Rpg.Tests`
- Demo サンプルを Import したら `Rpg.Samples.Demo.Tests`
