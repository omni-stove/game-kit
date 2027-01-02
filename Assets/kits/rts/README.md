# Real-Time Strategy Kit (`com.omnistove.game-kit.rts`)

リアルタイムストラテジーのキット。

## 導入

1. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.rts": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rts#v0.1.0"
   ```

2. 声で命令するなら、Game Kit の README の「導入」の 3. で whisper.cpp とモデルを入れる。入れなくても、マウスだけで遊べる。
3. `Tools > Game Kit > Rts > Build Scene` を選ぶ。`Assets/Rts/Scenes/Rts.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Rts.Editor.SceneBuilder.Build -rtsScenePath Assets/Rts/Scenes/Rts.unity` で作る。
4. 作ったシーンを開いて Play する。左クリックで選び、右クリックで動かす。V を押している間に話し、離すと命令になる。

## 遊ぶ

1. Escape を押すと、建物を置く場所を選んでいる間はそれをやめ、次に選んでいるものを外す。どちらも無いときに押すと止まり、音量や割り当てを変える画面が出る。パッドの Start でも止まる。
2. 止めている間は声の命令を受けない。もう一度 Escape か Start を押すと続きから動き、止めている間に押したボタンは続けた後に持ち越さない。
3. タッチの画面がある機器では、左に画面を動かすスティック、右に攻撃しながら進む・止まる・その場で守る・建てる・作る・取り消す・止めるのボタンが出る。

## 音と BGM を付ける

1. `Assets > Create > GameKit > Sound Catalog` でカタログを作り、効果音のクリップを足す。Id は `select`・`command`・`refused`・`shot`・`unitDestroyed`・`buildingDestroyed`・`buildingPlaced`・`constructed`・`produced`・`won`・`lost` にする。入れなかった Id の出来事は黙ったまま遊べる。
2. 作ったシーンの `Rts` の Bootstrap の Sound Catalog に入れる。
3. BGM を付けるなら、`Assets > Create > GameKit > Music Catalog` で遊んでいる間・勝ち・負け・引き分けの曲を入れたカタログを作り、Bootstrap の Music Catalog に入れる。入れなければ BGM は鳴らない。
4. Play して、選ぶ・命令する・撃ち合う・建てる・勝ち負けで音が鳴るのを聞く。

## 音の大きさ・間引き・振動を変える

1. キットの `Resources/Rts/sounds.json` を自分の Assets に写し、`key` ごとの `volume`・`minIntervalSeconds`・`maxVoices` を書き替えて、Bootstrap の Sounds に入れる。
2. 振動を変えるなら、キットの `Resources/Rts/feedback.json` を写して `buildingDestroyed`・`won`・`lost` の行の `rumble` を書き替え、Bootstrap の Feedback に入れる。
3. タッチのボタンを並べ替えるなら、キットの `Resources/Rts/touch-controls.json` を写して書き替え、Bootstrap の Touch Controls に入れる。
4. デモの音を変えるときは、取り込んだデモの `Resources/RtsDemo/sounds.json` と `Resources/RtsDemo/feedback.json` を書き替え、`Tools > Game Kit > Rts Demo > Build Scene` で組み直す。

## 前の版の Sounds の欄から移す

1. 前の版のシーンの Bootstrap の Sounds の欄に入れていたクリップを書き留めてから、この版に上げる。上げると欄が無くなる。
2. 「音と BGM を付ける」の 1. のカタログに、書き留めたクリップを欄の名前の Id で足す。Select は `select`、Command は `command`、Refused は `refused`、Shot は `shot`、Unit Destroyed は `unitDestroyed`、Building Destroyed は `buildingDestroyed`、Building Placed は `buildingPlaced`、Constructed は `constructed`、Produced は `produced`、Won は `won`、Lost は `lost` にする。
3. カタログを Bootstrap の Sound Catalog に入れて Play する。

## 配る

- 声の命令を使うなら、Game Kit の README の「配る」に従う。
