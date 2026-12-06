# Platformer Kit (`com.omnistove.game-kit.platformer`)

横スクロールのアクション (platformer) のキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.platformer": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/platformer#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Platformer > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Platformer.Editor.SceneBuilder.Build` で組み、保存先を `-platformerScenePath Assets/....unity` で替えられる。
2. Play すると、横から見た部屋に自機 (青い箱) が出る。白い印が向いている方が前。
3. A・D か矢印キー (ゲームパッドの左スティックか十字キー) で走り、Space (南ボタン) で跳ぶ。長く押すほど高く跳ぶ。
4. J (西ボタン) で前を攻撃し、敵 (赤い箱) を倒す。
5. 黄色いひし形に触れると能力が増える。ダッシュは左 Shift (右肩ボタン) で使える。
6. 緑の柱に触れるとセーブする。部屋の端の開いた所から隣の部屋へ移る。
7. ゴールの部屋に着けば勝ち、体力が尽きるか穴に落ちれば負け。決まったら Enter (Start) を押す。負けたときは最後のセーブから、勝ったときは始めから遊ぶ。
8. Console に `[Platformer]` で始まる行が出る。

## 差し替える

1. `Resources/Platformer/rooms.json` の `rooms` に部屋を書く。`tiles` は上の行が部屋の上で、`#` が固い床、`-` がすり抜け床、`^` がとげ、`.` が空き。`exits` の `to` と `toExit` で隣の部屋の出口とつなぐ。
2. `Resources/Platformer/abilities.json`・`enemies.json`・`behaviors.json` で能力・敵・敵の動きを書き換える。取得物の `ability` と部屋の敵の `kind` には、その `id` を書く。
3. `Resources/Platformer/tuning.json` で走る速さ・跳ぶ高さ・体力などを変える。`cameraHeight` でカメラが映す縦の長さを変える。
4. `Resources/Platformer/input.json` でキーやボタンを付け替える。操作の名前 (`Move`・`Jump`・`Dash`・`Attack`・`Restart`) は残す。
5. キットのファイルを書き換えずに別のゲームにするときは、同じ形の JSON をゲームのフォルダに置き、組んだシーンの `Platformer` に付いた `Bootstrap` の同じ名前の欄に入れる。
6. 見た目は `Bootstrap` の `Look` の欄にプレハブを入れる。マスは `Solid`・`Platform`・`Spike`、自機は `Player`、セーブ地点は `Save Point`、敵の弾は `Shot`、攻撃の当たりは `Attack` に入れる。
7. 敵・取得物・部屋の背景は、`Look` の `Entries` に JSON の `visualId` (`enemy.walker`・`ability.dash`・`room.entry` など) とプレハブを組にして足す。取得物は手に入る能力の `visualId` で引かれる。
8. マス・取得物・弾・攻撃の当たり・部屋の背景のプレハブは、中心を原点に 1 x 1 x 1 で作る。自機・敵・セーブ地点のプレハブは足元を原点に、右を向けて作る。
9. 音は `Bootstrap` の `Sounds` の欄にクリップを入れる。空の欄は鳴らない。
10. 始まりの部屋や `cameraHeight` を変えたら、シーンを組み直す。

キットの JSON を書き換えずにゲームの JSON を使うときは、Demo サンプルを手本にする。

1. Package Manager で Platformer Kit の Samples から Demo を Import する。
2. `Tools > Game Kit > Platformer Demo > Build Scene` でシーンを組み、Play する。キットとは部屋のつながりが違い、二段ジャンプ・ダッシュ・壁ジャンプの順に能力が手に入る。W か上矢印でも跳べ、K でもダッシュできる。
   コマンドラインからは `-batchmode -quit -executeMethod Platformer.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-platformerDemoScenePath Assets/....unity` で替えられる。
3. 取り込んだ Demo の `Resources/PlatformerDemo/` を、ゲームの名前の Resources フォルダに写して書き換える。
4. `DemoSceneBuilder` を写し、`ResourcesFolder` をそのフォルダの名前に、`MenuPath` と `ScenePathArgument` をゲームのものに替えて、シーンを組み直す。

## 確かめる

- `dotnet test dotnet/Platformer.Core.Tests`
- Unity の Test Runner の EditMode で `Platformer.Core.Tests` と `Platformer.Tests`
