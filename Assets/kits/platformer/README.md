# Platformer Kit (`com.omnistove.game-kit.platformer`)

横スクロールのアクション (platformer) のキット。

## 導入

1. Game Kit の README の「導入」に従い、`com.omnistove.game-kit` を先に `Packages/manifest.json` の `dependencies` に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.platformer": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/platformer#v0.1.0"
   ```

3. `Tools > Game Kit > Platformer > Build Scene` を選ぶ。`Assets/Platformer/Scenes/Platformer.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Platformer.Editor.SceneBuilder.Build -platformerScenePath Assets/Platformer/Scenes/Platformer.unity` で作る。
4. 作ったシーンを開いて Play する。

## 遊ぶ

1. 遊んでいる間に Escape かパッドの Start を押すと止まり、設定の画面が出る。上下で項目を選び、左右で音量などを変える。もう一度押すと閉じて続きから動く。止めている間に押したボタンは、続けた後に持ち越さない。
2. 勝つか負けた後は、Enter かパッドの Start でやり直す。
3. タッチの画面の機器では、左下のスティックで動き、右下のボタンで跳ぶ・攻撃・ダッシュをし、右上のボタンで止める。
4. 始めからゴールまで着くと、その回の動きが残る。次に始めから遊ぶと、一番速かった回の自機が半透明で同じ部屋にいる間だけ一緒に走る。負けてセーブから続けた回も残るが、その回でまだセーブしていないのに前に残したセーブへ戻った回は残らない。

## 効果音を付ける

1. Project ウィンドウで `Create > GameKit > Sound Catalog` を選び、カタログを作る。
2. カタログの Clips に行を足し、Id に `Resources/Platformer/sounds.json` の `key` を書いて、その出来事で鳴らすクリップを入れる。クリップを入れなかった出来事は鳴らずに遊べる。
3. 作ったシーンの Platformer の Bootstrap の Sound Catalog に入れて Play する。

## 効果音の大きさと重なりを変える

1. キットの `Resources/Platformer/sounds.json` を自分の Assets に写す。
2. 行の `volume`・`pitchJitter`・`maxVoices`・`minIntervalSeconds` を書き替える。1 つの出来事に何種類かのクリップを混ぜて鳴らすときは、`clips` にカタログの Id を並べる。
3. 作ったシーンの Bootstrap の Sounds に入れて Play する。

## Bootstrap の Sounds の欄に入れていたクリップをカタログへ移す

1. 前の版で作ったシーンを開き、キットを上げる前に Bootstrap の Sounds の欄ごとに入れていたクリップを書き留める。
2. キットを上げた後、「効果音を付ける」の手順でカタログを作り、書き留めた欄の名前の頭を小文字にして空白を詰めた Id (Player Hurt なら `playerHurt`) でクリップを入れる。
3. カタログを Bootstrap の Sound Catalog に入れて、シーンを保存する。

## BGM を付ける

1. Project ウィンドウで `Create > GameKit > Music Catalog` を選び、カタログを作る。
2. Match に遊んでいる間の曲、Victory に勝った後の曲、Defeat に負けた後の曲を入れる。入れなかった場面は無音で遊べる。
3. 作ったシーンの Platformer の Bootstrap の Music Catalog に入れて Play する。

## ヒットストップ・振動・出来事の音を変える

1. キットの `Resources/Platformer/feedback.json` を自分の Assets に写す。
2. `key` が `playerHurt`・`attackHit`・`enemyKilled`・`abilityGained`・`saved`・`won`・`lost` の行の `hitStop`・`rumble`・`sound` を書き替える。`sound` には sounds.json の `key` を書く。消した行の出来事では何も出ない。
3. 作ったシーンの Bootstrap の Feedback に入れて Play する。

## タッチ操作の並べ方を変える

1. キットの `Resources/Platformer/touch-controls.json` を自分の Assets に写す。
2. ボタンの `x`・`y`・`radius` を書き替える。足すボタンの `action` には、キットの `Resources/Platformer/input.json` の Platformer のアクションの名前を書く。
3. 作ったシーンの Platformer の Kit Host の Touch Controls に入れ、タッチの画面の機器で Play する。

## ゴーストを消す・姿を替える

1. 一緒に走る自機を出さないときは、キットの `Resources/Platformer/tuning.json` を自分の Assets に写して `ghost` を `false` にし、作ったシーンの Bootstrap の Tuning に入れる。
2. 姿を替えるときは、足元を原点にし右を向いた prefab を作り、作ったシーンの Bootstrap の Look の Ghost に入れる。

## ポーズの画面を差し替える

1. 作ったシーンの Platformer の GameObject に Settings Menu Host と Settings Menu Screen を足す。
2. Settings Menu Screen の View Prefab に自分の画面の prefab を入れて Play する。

## 自機と敵をコマ送りの絵にする

1. 自機か敵の差し替えの prefab に `SpriteRenderer` と `SpriteFlipbook` を付け、`SpriteFlipbook` の Frames にクリップの Id ごとのコマの絵を入れる。Id を `idle`・`run`・`jump`・`fall`・`attack`・`defeated` にすると、止まる・走る・跳ぶ・落ちる・攻撃・やられの状態ごとに切り替わる。
2. 別の Id にするときは、キットの `Resources/Platformer/tuning.json` を自分の Assets に写し、`flipbookStates` で状態ごとのクリップの Id を書き替えて、作ったシーンの Bootstrap の Tuning に入れる。
3. 作ったシーンの Bootstrap の Look で、自機は Player、敵は Entries の欄にその prefab を入れて Play する。
