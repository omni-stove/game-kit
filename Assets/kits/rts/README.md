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

## 配る

- 声の命令を使うなら、Game Kit の README の「配る」に従う。
