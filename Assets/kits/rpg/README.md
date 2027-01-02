# RPG Kit (`com.omnistove.game-kit.rpg`)

ロールプレイングゲームのキット。

## 導入

1. Game Kit の README の「導入」に従い、`Packages/manifest.json` の `dependencies` に `com.omnistove.game-kit` を先に足す。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. 同じ `dependencies` にこのキットを足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.rpg": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rpg#v0.1.0"
   ```

3. `Tools > Game Kit > Rpg > Build Scene` を選ぶ。`Assets/Rpg/Scenes/Rpg.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Rpg.Editor.SceneBuilder.Build -rpgScenePath Assets/Rpg/Scenes/Rpg.unity` で作る。
4. 作ったシーンを開いて Play する。

デモで遊ぶときは、`Window > Package Manager` でこのキットの `Samples` から `Demo` を Import し、`Tools > Game Kit > Rpg > Build Demo Sample Scene` を選んでできたシーンを開いて Play する。

## 音を付ける

1. `Assets` の下で `Create > GameKit > Sound Catalog` を選び、効果音のカタログを作る。
2. カタログの `Clips` に、`Resources/Rpg/sounds.json` (デモは `Resources/RpgDemo/sounds.json`) の `clips` に書いた Id と同じ Id でクリップを入れる。入れなかった Id の音は鳴らさずに遊べる。
3. 音量・間引き・同時に鳴らす数を変えるときは、`Resources/Rpg/sounds.json` を写してゲームの中に置き、シーンの `Rpg` の Bootstrap の `Sounds Data` に入れる。
4. `Create > GameKit > Music Catalog` で曲のカタログを作る。タイトルは `Menu`、遊んでいる間は `Match`、戦闘に勝ったときは `Victory`、全滅は `Defeat`、クリアは `Match End` に曲を入れる。
5. マップごとの曲は、カタログの `Areas` に `Resources/Rpg/maps.json` のマップの `visualId` を Id にして入れる。戦闘の曲は `rpg.battle` を Id にして入れる (Bootstrap の `Battle Music Area` で替えられる)。
6. 作った 2 つのカタログを、Bootstrap の `Sound Catalog` と `Music Catalog` に入れる。空の欄は `Resources` のカタログを使い、それも無ければ効果音も曲も鳴らさずに遊べる。
7. 戦闘の被弾・撃破とエンカウントの振動を変えるときは、`Resources/Rpg/feedback.json` を写して Bootstrap の `Feedback Data` に入れる。

## 設定とタッチ操作

- Play 中に Esc でメニューを開き、`設定` を選ぶと音量・操作・キーの割り当ての画面が開く。設定はこのキットの名前 (`Rpg`) を頭にしたキーで保存する。頭を替えるときは Bootstrap の `Settings Key Prefix` に書く。
- ウィンドウを離れると、フィールドと戦闘を止めて設定の画面を開く。
- タッチ操作は Touchscreen のある機器でだけ出る。並べ方を変えるときは `Resources/Rpg/touch-controls.json` を写して Bootstrap の `Touch Controls` に入れる。

## 前の版の Sounds の欄からクリップを移す

前の版でシーンの Bootstrap の `Sounds` と、Adventure・BattleScreen・MenuScreen の `Sounds` の欄に入れていたクリップは、次の手順でカタログへ移す。シーンを組み直すと前の欄は消えるので、組み直す前に欄ごとのクリップを書き留めておく。

1. 上の「音を付ける」の手順 1 で効果音のカタログを作る。
2. 前の欄の名前から空白を除き、頭を小文字にしたものを Id にして (`Footstep` は `footstep`、`Level Up` は `levelUp`)、同じクリップをカタログの `Clips` に入れる。
3. 前の `Music` のクリップは曲のカタログの `Match` に、`Map Music` の行は `Areas` に同じ Id で、BattleScreen の `Battle Music` は `Areas` の `rpg.battle` に入れる。
4. `Tools > Game Kit > Rpg > Build Scene` でシーンを組み直し、Bootstrap の `Sound Catalog` と `Music Catalog` に 2 つのカタログを入れる。
