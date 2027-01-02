# 3D Action Kit (`com.omnistove.game-kit.action3d`)

3D アクションのキット。

## 導入

1. Game Kit の README の「導入」に従い、`com.omnistove.game-kit` を `Packages/manifest.json` の `dependencies` に先に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.action3d": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/action3d#v0.1.0"
   ```

3. `Tools > Game Kit > Action 3D > Build Scene` を選ぶ。`Assets/Action3D/Scenes/Action3D.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Action3D.Editor.SceneBuilder.Build -action3dScenePath Assets/Action3D/Scenes/Action3D.unity` で作る。
4. 作ったシーンを開いて Play する。

デモを組むなら、`Window > Package Manager` で 3D Action Kit を選び、`Samples` の `Demo` の `Import` を押してから `Tools > Game Kit > Action 3D Demo > Build Scene` を選ぶ。コマンドラインからは `-batchmode -quit -executeMethod Action3D.Samples.Demo.Editor.DemoSceneBuilder.Build` で作る。

## 音を付ける

1. Project で `Create > GameKit > Sound Catalog` を選び、カタログを作る。
2. カタログの `Clips` に行を足し、`Id` に `Resources/Action3D/sounds.json` の `key` を、その隣に鳴らす効果音を入れる。入れなかった `key` の出来事は音を鳴らさずに進む。
3. シーンの `Action3D` を選び、インスペクタの `Sound Catalog` の欄にカタログを入れる。
4. 音量・ピッチの揺れ・続けて鳴らすときの間引きと上限を変えるなら、`Resources/Action3D/sounds.json` を自分の Resources の別のフォルダに写して書き換え、`Action3D` の `Sound Json` の欄に入れる。
5. 曲を付けるなら、`Create > GameKit > Music Catalog` でカタログを作り、`Match` に遊んでいる間の曲を、`Victory` と `Defeat` に勝ったときと負けたときの曲を入れて、`Action3D` の `Music Catalog` の欄に入れる。ステージごとに曲を替えるなら、`Areas` の `Id` に `stages.json` のステージの `id` を書いて曲を入れる。

### `Sounds` の欄からカタログへ移す

前の版で `Action3D` の `Sounds` の欄にクリップを入れていたなら、次の順に移す。

1. 上の手順 1 のカタログを作る。
2. `Sounds` の欄ごとに、欄の名前の頭を小文字にして詰めた名前 (`Door Opened` なら `doorOpened`) を `Id` にした行をカタログに足し、その欄にあったクリップを入れる。
3. 上の手順 3 のとおり、カタログを `Sound Catalog` の欄に入れる。

## 手触りを変える

1. `Resources/Action3D/feedback.json` を自分の Resources の別のフォルダに写し、出来事の `key` ごとに `hitStop`・`rumble`・`screenEffect`・`sound` を書き換える。`sound` には `sounds.json` の `key` を書く。
2. シーンの `Action3D` を選び、インスペクタの `Feedback` の欄に写した JSON を入れる。`sound` に新しい `key` を書いたなら、同じ `key` の行を足した `sounds.json` を `Sound Json` の欄に入れる。

## タッチ操作を並べ替える

タッチ操作は Touchscreen のある機器でだけ、`Resources/Action3D/touch-controls.json` の並べ方で出る。

1. `Resources/Action3D/touch-controls.json` を自分のフォルダに写し、ボタンとスティックの `x`・`y`・`radius` を書き換える。
2. シーンの `Action3D` に `Add Component > GameKit > Kit Host` で `Kit Host` を足し、`Touch Controls` の欄に写した JSON を入れる。

## 遊ぶ

ポーズは Escape (ゲームパッドなら Start) で開き、もう一度押すと閉じる。ゲームが終わった後は Enter (ゲームパッドなら Start) で遊び直す。

ポーズを開いている間はゲームとカメラが止まり、音量と操作を変えられる。

タッチ操作では、左下のスティックで歩き、右下のスティックでカメラを回し、右下の 2 つのボタンで跳ぶ・ヒップドロップする。右上のボタンでポーズを開き、終わった後は同じボタンで遊び直す。
