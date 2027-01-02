# Adventure Kit (`com.omnistove.game-kit.adv`)

アドベンチャーのキット。

## 導入

1. このキットが使う Game Kit を先に `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. 同じ `dependencies` にこのキットを足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.adv": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/adv#v0.1.0"
   ```

3. **Edit > Project Settings > Player > Active Input Handling** を `Input System Package (New)` か `Both` にする。
4. `Tools > Game Kit > Adv > Build Scene` を選ぶ。`Assets/Adv/Scenes/Adv.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Adv.Editor.SceneBuilder.Build -advScenePath Assets/Adv/Scenes/Adv.unity` で作る。
5. 作ったシーンを開いて Play する。

## 音を付ける

1. Project ウィンドウで **Create > GameKit > Sound Catalog** を選び、効果音のカタログを作る。
2. カタログの **Clips** に、`Resources/Adv/sounds.json` の `key` と同じ Id でクリップを足す。
3. シーンの `Adv` を選び、**Bootstrap** の **Sound Catalog** にカタログを入れる。
4. **Create > GameKit > Music Catalog** で曲のカタログを作り、**Menu** (タイトル)・**Match** (遊んでいる間)・**Defeat** (ゲームオーバー)・**Match End** (結末) に曲を入れる。
5. **Bootstrap** の **Music Catalog** にそのカタログを入れる。
6. 鳴らし方 (音量・続けて鳴らすときの間隔と上限) を替えるなら、`Resources/Adv/sounds.json` を自分の Assets に写して書き替え、**Bootstrap** の **Sound Tuning** に入れる。

## 前の版の Sounds の欄から移す

前の版では **Bootstrap** の **Sounds** にクリップを入れていた。新しい版に替えるとその欄は消える。

1. 替える前に、**Sounds** の各欄に入れていたクリップを書き留める。
2. キットを新しい版に替える。
3. 「音を付ける」の手順でカタログを作り、**Advance**・**Cursor**・**Choose**・**Evidence**・**Correct**・**Wrong** に入れていたクリップを、欄の名前を小文字で始めた Id (`Advance` なら `advance`) で **Clips** に足す。
4. **Music** に入れていた曲は、Music Catalog の **Match** に入れる。タイトルでも同じ曲を流すなら **Menu** にも入れる。

## 設定とタッチ操作

- 遊んでいる間に **M** (ゲームパッドは **Select**) でメニューを開き、「設定」を選ぶと音量・操作・キーの割り当てを替えられる。**Esc** (ゲームパッドは右のボタン) で戻ると、メニューの「設定」の行に戻る。
- ウィンドウを離れると止まり、設定の画面が開く。
- タッチパネルのある機器では、画面にボタンが出る。並べ方を替えるなら、`Resources/Adv/touch-controls.json` を自分の Assets に写して書き替え、**Bootstrap** の **Touch Controls** に入れる。
- 正解・間違い・突き付けの振動と画面効果を替えるなら、`Resources/Adv/feedback.json` を自分の Assets に写して書き替え、**Bootstrap** の **Feedback** に入れる。
