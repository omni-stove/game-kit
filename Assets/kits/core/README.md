# Game Kit (`com.omnistove.game-kit`)

ジャンルによらず、どのゲームでも使う土台だけを持つ UPM パッケージ。ジャンルごとのキット (`Assets/kits/<ジャンル>`) はこれに依存する。

## 導入

1. `Packages/manifest.json` の `dependencies` に、ゲームのキットより先に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. ネット対戦を使うなら、`Assets/Plugins/LiteNetLib` を入れる。

## サンプル `Minimal`

1. Package Manager の Game Kit の Samples から `Minimal` を取り込む (このリポジトリでは `Assets/Samples/GameKitMinimal/` に入っている)。
2. `Tools > Game Kit > Minimal Sample > Build Scene` でシーンを組む。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build` で組み、保存先を `-minimalScenePath Assets/....unity` で替えられる。
3. Play する。最初に使用許諾・テレメトリ・クラウドセーブへの同意を 1 つずつ尋ねるので、HUD に出るキーで答える。使用許諾に同意するまでは遊べず、テレメトリとクラウドセーブは同意するまで何も送らない。答えはサンプルの保存先に残り、次の起動では尋ねない。
4. 操作は HUD に出る。タッチの画面 (Device Simulator を含む) では、左下のスティックと右側のボタンでも操作できる。
5. 中身を変えるなら、サンプルの `Resources/GameKitMinimal/` の JSON を書き換えるか、ブートストラップの欄に自分の JSON・プレハブ・材質を入れる。的の数や陣営を変えたらシーンを組み直す。
