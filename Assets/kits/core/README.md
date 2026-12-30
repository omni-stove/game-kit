# Game Kit (`com.omnistove.game-kit`)

ジャンルによらず、どのゲームでも使う土台だけを持つ UPM パッケージ。ジャンルごとのキット (`Assets/kits/<ジャンル>`) はこれに依存する。

## 導入

1. `Packages/manifest.json` の `dependencies` に、ゲームのキットより先に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. `Assets/Plugins/LiteNetLib` を入れる。
3. 声の命令を使うなら、git・CMake・C/C++ のコンパイラー・curl を入れ、Unity プロジェクトの根で打つ (このリポジトリでは `make whisper`)。今の OS 向けの whisper.cpp とモデルが置かれる。モデルの大きさは引数で選ぶ (`make whisper medium`)。

   ```sh
   sh Library/PackageCache/com.omnistove.game-kit@*/Tools~/whisper.sh
   ```

4. メッシュの LOD を作るなら、git・CMake・C/C++ のコンパイラーを入れ、Unity プロジェクトの根で打つ (このリポジトリでは `make meshopt`)。今の OS 向けの meshoptimizer が `Assets/Plugins/Meshopt/<OS>/` に置かれ、最後に `meshopt: done` の行が出る。2 度目からは、同じ版で作ったライブラリがあれば作り直さずに `skipping the build` の行が出る。開いている Editor が古いライブラリを読み込んでいたら、Editor を開き直す。

   ```sh
   sh Library/PackageCache/com.omnistove.game-kit@*/Tools~/meshopt.sh
   ```

5. URP のプロジェクトで放射状ブラーを使うなら、`Tools > Game Kit > Install Radial Blur Feature` を選ぶ。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Runtime.Universal.Editor.RadialBlurFeatureInstaller.InstallAll` で付ける。付けた先が Console に `[RadialBlur]` の行で出る。
6. 2D の画像を使うなら、`Assets > Create > Game Kit > Sprite Import Settings` で設定を作り、Inspector で画像を置くフォルダを足す。そのフォルダに入れた画像は、Inspector で決めた設定で取り込まれる。設定を作る前から置いてあった画像は、フォルダを右クリックして `Reimport` を選ぶ。
7. フォルダの画像を 1 枚のアトラスにまとめるなら、`Tools > Game Kit > Build Sprite Atlases` を選ぶ。画像を足したり消したりしたら、もう一度選んで作り直す。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Editor.SpriteAtlasBuilder.BuildAll` で作る。作ったアトラスが Console に `[SpriteAtlas]` の行で出る。

## 焼いた布を流す

計算した布の揺れを焼いておき、実行中は計算せずに GPU で流す。カットシーン、背景の旗やカーテン、同じ揺れをたくさん並べる場面に使う。焼いた布はキャラの動きや当たりに反応しないので、操作に合わせて揺らす布は焼かずに `ClothDeformer` のまま計算する。

1. 布を付けたシーンの `ClothDeformer` の Inspector で、右上のメニューから `Bake` を選ぶ (Play 中は選べない)。メッシュの隣に `<メッシュ名>_baked.asset` ができ、Console に `[Cloth]` の行で焼いたフレームの数が出る。コマンドラインからは次で焼く。`-clothBakeTarget` には布が 1 つだけ付いたプレハブかシーンを渡す。

   ```sh
   Unity -batchmode -quit -executeMethod GameKit.Cloth.Editor.ClothBakeCommandLine.Run -clothBakeTarget Assets/Flag.prefab -clothBakeOut Assets/Flag_baked.asset -clothBakeSpec flag_bake.json
   ```

2. `-clothBakeSpec` の JSON で焼き方を変える。省いたキーは既定値のまま。`_frameRate` は焼くフレームレート (fps)、`_duration` は焼く長さ (秒)、`_warmUpSeconds` は焼き始める前に布を動かしておく長さ (秒。ループの継ぎ目で形が飛ぶときに延ばす)、`_toleranceMillimeters` は圧縮で許す位置のずれ (mm)、`_texelLayout` は頂点を並べる向き (`0` は頂点の順、`1` は UV の並び。縫い目のある布は `1` にする)。

   ```json
   { "_frameRate": 30, "_duration": 2, "_warmUpSeconds": 1, "_toleranceMillimeters": 1, "_texelLayout": 1 }
   ```

3. 容量を減らすなら、焼いた `.asset` の Inspector で右上のメニューから `Compress` を選ぶ。隣に `<焼いた clip の名前>_Dct.asset` ができ、Console の `[Cloth]` の行に圧縮率と最大誤差が出る。コマンドラインからは次で圧縮する。`-clothDctToleranceMm` を省くと、前に圧縮したときの許容誤差を引き継ぐ。

   ```sh
   Unity -batchmode -quit -executeMethod GameKit.Cloth.Editor.ClothDctCommandLine.Run -clothDctSource Assets/Flag_baked.asset -clothDctOut Assets/Flag_baked_Dct.asset -clothDctToleranceMm 1
   ```

4. 流す GameObject に `Add Component` から `Cloth Baked Player` を足し、`Clip` に焼いた `.asset` か、`Compressed Clip` に圧縮した `.asset` のどちらか一方を入れる。再生の速さとループは `Playback` で変える。Play すると流れ始める。
5. 見比べるなら `Tools > Game Kit > Cloth Demo > Build Scene` を選んで Play する。計算中のスカートの右に、焼いたままのものと圧縮したものが同じ揺れ方で流れる。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Cloth.Editor.ClothDemoBuilder.Build` で組む。

## ノイズを使う

1. ノイズの組み合わせを JSON に書き、`Assets` の下に置く。`root` に節を 1 つ書き、`type` で節の種類を選ぶ。`seed` は乱数の種。省いたキーは既定値のまま。

   ```json
   { "seed": 1337, "root": { "type": "FBm", "octaves": 4, "source": { "type": "OpenSimplex2", "frequency": 0.02 } } }
   ```

2. `Assets > Create > Game Kit > Noise Setting` で設定を作り、Inspector の `Spec` に 1 の JSON を入れる。`Spec` が空なら OpenSimplex2 を 1 つ使う。
3. 見た目を確かめるなら、設定を選んで `Tools > Game Kit > Noise > Bake Preview` を選ぶ。設定の隣に `<設定の名前>.png` ができ、Console に `[Noise]` の行で書いた先と大きさが出る。何も選ばずに選ぶと、プロジェクトのすべての設定を焼く。PNG の大きさと範囲は Inspector の `Preview Width`・`Preview Height`・`Preview Origin`・`Preview Units Per Pixel` で、黒と白にする値は `Preview Range` で変える。コマンドラインからは次で焼く。`-noiseSetting` を省くとすべての設定を焼き、`-noiseOut` は `-noiseSetting` と一緒にだけ渡せる。

   ```sh
   Unity -batchmode -quit -executeMethod GameKit.Editor.NoisePreviewBaker.BakeFromCommandLine -noiseSetting Assets/Terrain.asset -noiseOut Assets/Terrain.png
   ```

## メッシュの LOD を作る

「導入」の 4. で meshoptimizer を置いてから行う。置いていないと、Console の `[Mesh]` の行に入れ方が出て、何も書かれない。

1. Project でメッシュかモデル・プレハブを選び、右クリックして `Game Kit > Mesh > Create LODs` を選ぶ (メニューの `Assets > Game Kit > Mesh > Create LODs` でも同じ)。メッシュの隣に `<メッシュ名>_LODs.asset` (モデルの中のメッシュは `<モデル名>_<メッシュ名>_LODs.asset`) ができ、Console に `[Mesh]` の行で段ごとの三角形の数と誤差、最後に保存した段の数が出る。作り直すと同じアセットに書き直すので、置いた先からの参照は切れない。
2. 減らし方を変えるなら、`Assets > Create > Game Kit > Mesh LOD Setting` で設定を作り、Inspector の `Spec` の `Levels` に段を足して `Ratio` (残す三角形の割合) と `Max Error` (許す形の崩れ) を決める。メッシュと一緒にこの設定を選んで 1. のメニューを選ぶと、この設定で作る。
3. できたアセットは、主の `<メッシュ名>_LOD0` が元のメッシュと同じ三角形の段で、中の `<メッシュ名>_LOD1`・`_LOD2`… が後の段になる。GameObject に `Add Component` から `LOD Group` を足し、段ごとに置いたメッシュのそれぞれへ入れる。
4. コマンドラインからは次で作る。`-meshLodTarget` にはメッシュを 1 つだけ持つアセットを渡す。`-meshLodSpec` には 2. の設定の `.asset` か、次の JSON を渡す。省くと既定の作り方で、`-meshLodOut` を省くと 1. と同じ場所に書く。meshoptimizer が置かれていないと失敗で終わる。

   ```sh
   Unity -batchmode -quit -executeMethod GameKit.Meshes.Editor.MeshLodCommandLine.Run -meshLodTarget Assets/Rock.fbx -meshLodSpec rock_lod.json -meshLodOut Assets/Rock_LODs.asset
   ```

   ```json
   { "_levels": [ { "_ratio": 0.5, "_maxError": 0.01 }, { "_ratio": 0.25, "_maxError": 0.02 } ] }
   ```

5. 焼いた布にも LOD を持たせるなら、「焼いた布を流す」の 1. の `-clothBakeSpec` の JSON に `_lod` を足して焼く。中身は 4. の JSON と同じ。焼くと Console の `[Cloth]` の行に段ごとの三角形の数が出て、圧縮しても段は引き継がれる。`Cloth Baked Player` は、布が画面の高さに対して `Playback` の `Lod Transition Heights` の割合より小さく映ると次の段に替える。meshoptimizer が置かれていないと、`[Cloth]` の行に入れ方が出て LOD なしで焼かれる。

   ```json
   { "_frameRate": 30, "_duration": 2, "_lod": { "_levels": [ { "_ratio": 0.5, "_maxError": 0.01 } ] } }
   ```

## エフェクトを差し替える

着弾 (`Assets > Create > GameKit > Surface Impact Catalog` の `Surfaces` の各行の `Effect Asset`) や機体のベイパー (`Aircraft Effects` の `Vapor Effect`) のように、エフェクトのアセットを入れる欄で出すエフェクトを替える。欄が空なら隣のプレハブの欄を使う。両方空のとき、着弾は何も出さず、ベイパーだけはコードで白い線を作って出す。

1. ParticleSystem などのプレハブで出すなら、`Assets > Create > GameKit > Prefab Effect` でアセットを作り、Inspector の `Prefab` にプレハブを入れる。消すまでの秒数の上限は `Max Lifetime` で決める (0 なら粒が消えるまで残す)。
2. 1. で作ったアセットを、替えたい欄に入れて Play する。
3. Effekseer で作ったエフェクトを出すなら、`com.omnistove.game-kit.effekseer` を入れ、その `README.md` の手順でアセットを作って 2. と同じ欄に入れる。

## 壊れる建物を置く

撃たれたり爆発に巻き込まれたりすると部品ごとに壊れ、支えを失った部品が崩れ落ちる建物を置く。

1. 建物の根の GameObject に `Add Component` から `Destructible Structure` を足し、`Destruction Enabled` に印を付ける。
2. 部品にする子の GameObject それぞれに当たり判定と `Destructible Piece` を足し、`Index` に 0 から部品の数 - 1 までを重ならないように振る。地面に接する部品は `Grounded` に印を付け、硬くする部品は `Max Health` を上げる。
3. 破片の見た目や数を変えるなら、シーンに空の GameObject を置いて `Debris Pool` を足し、Inspector で `Debris Prefab`・`Capacity`・`Lifetime` を決めて、建物の `Debris Pool` に入れる。入れなければ、Play 中に仮の箱の破片を出すものが作られる。破片がものを押す強さは `Density` と `Min Mass` で、破片の大きさと飛ぶ向きは建物の `Min Fragment Size`・`Max Fragment Size`・`Fragment Size Ratio`・`Fragment Upward Bias` で決める。
4. Play して、ジャンルのキットの武器や爆発で部品を壊す。壊れた部品と崩れた部品が Console に `[Destruction]` の行で出る。

## エリアごとに曲を替える

1. `Assets > Create > GameKit > Music Catalog` で曲の一覧を作り、作られた名前のまま `Assets/Resources/Presentation` に置く。もう置いてあれば、それを使う。
2. Inspector の上から 2 つ目の曲の欄 (試合中の曲) に、どのエリアでもない場所の曲を入れ、`Areas` にエリアの `Id` と曲を足す。
3. 小節の切れ目で替えるなら、`Timings` に曲と `Bpm` を足す。足さなければフェードで替わる。替わる前と後の両方の曲に足し、テンポが近ければ、小節をそろえて重ね、途中で低音を入れ替えてつなぐ。重ねる長さは `Mix Bars`、切る低音の高さは `Low Cut Hz` で決める。
4. シーンにエリアの範囲になる GameObject を置き、`Add Component` から `Box Collider` などの Collider と `Music Area Zone` を足す。Collider は `Is Trigger` に印を付け、`Area Id` に 2. の `Id` を書く。町が平原の中にあるように範囲を重ねるなら、内側の `Priority` を大きくする。
5. シーンの GameObject 1 つに `Music Area Follower` を足し、`Target` にプレイヤーを入れる。
6. Play してエリアを移る。Console の `[Music]` の行に、移ったエリアと曲が出る。境目で曲が替わりすぎるか、替わるのが遅ければ、1. の `Area Settle Seconds` を変える。

## リズムゲームの譜面を書く

1. 譜面を JSON に書き、`Assets` の下に置く。`tempo` の `changes` に BPM が変わる拍を並べ、`notes` にノーツを 1 つずつ書く。長押しは `holdBeats` に長さ (拍) を書く。同じレーンで重なったノーツと、`laneCount` の外のレーンは、読むときに `notes[2].beat` のような項目の場所付きで断られる。

   ```json
   { "version": 1, "laneCount": 4, "tempo": { "offsetSeconds": 0, "changes": [ { "beat": 0, "bpm": 120, "beatsPerBar": 4 }, { "beat": 32, "bpm": 150 } ] },
     "notes": [ { "id": "n1", "lane": 0, "beat": 4 }, { "id": "n2", "lane": 2, "beat": 5, "holdBeats": 2 } ] }
   ```

2. 曲を選んで遊ぶ所まで組むなら、`com.omnistove.game-kit.rhythm` を入れ、その `README.md` の手順で 1. の譜面を置く。
3. 測った音の遅れは `Application.persistentDataPath` の下の `saves/latency.json` に保存される。消すと補正は 0 に戻り、Rhythm Kit では次に曲を決めたときに測り直す。

## 手触りを JSON で決める

当てた・倒した・やられたといった出来事のキーごとに、ヒットストップ・ゲームパッドの振動・画面効果をまとめて出す。

1. 出来事を出す GameObject に `Add Component` から `Feedback Player` を足す。
2. JSON を書いて `Tuning` に入れるか、`Resources/Tuning/feedback.json` に置く。`feedbacks` に出来事ごとの行を並べ、`key` に出来事のキーを、止める強さを `hitStop` に `light`・`medium`・`heavy` のどれかで、振動を `rumble` の `low`・`high`・`seconds` で、画面効果を `screenEffect` で書く。行の無い出来事では何も出さない。

   ```json
   { "feedbacks": [ { "key": "enemyKilled", "hitStop": "medium", "rumble": { "low": 0.3, "high": 0.4, "seconds": 0.12 } } ] }
   ```

3. 止める秒数を変えるなら、JSON を `Hit Stop Tuning` に入れるか、`Resources/Tuning/hit-stop.json` に置く。
4. 画面効果を出すなら、カメラに付けた `Screen Effects` を同じ名前の欄に入れる。空なら画面効果だけを出さない。
5. shmup・platformer・action3d・topdown の各キットは、キットの `feedback.json` を読む。変えるときは各キットの `README.md` の手順に従う。

## ポーズして設定を開く

止める・続ける・音量・操作・キー割り当ての進みだけを持ち、画面は持たない。

1. `Add Component` から `Settings Menu Host` を足し、`Key Prefix` にゲームの名前 (`MyGame` など) を入れる。音量・操作・キー割り当ては PlayerPrefs の `<Key Prefix>.VolumeSettings`・`<Key Prefix>.ControlSettings`・`<Key Prefix>.InputBindingOverrides` に保存される。Editor では `Edit > Clear All PlayerPrefs` で既定に戻る。
2. ページの並びを変えるなら、JSON を書いて `Tuning` に入れるか、`Resources/Tuning/settings-menu.json` に置く。`pages` に画面 (`page`) ごとの `items` を並べ、項目ごとに `id`・`labelKey`・`kind` を、増減の幅を `step` で書く。書いたページは既定の並びと混ぜずにそのまま使う。
3. 止まっている間の画面と設定の画面は、ゲームで作る。shmup・platformer・action3d・topdown の各キットでは、Escape かゲームパッドの Start で開いて閉じる。

## 入力を記録して再生する

固定の刻みごとの入力だけを記録し、再生した進みが記録した状態の値と合うかを確かめる。shmup のキットのリプレイと platformer のキットのゴーストはこれで記録する。

1. 記録は `Application.persistentDataPath` の下の `saves` に `<頭>-<日時>.json` で保存され、残している記録の並びが `<頭>.index.json` に入る。shmup のキットの頭は `shmup-replay`。数が上限を超えると、古い記録から消える。
2. 記録を消すなら、記録のファイルと `<頭>.index.json` を一緒に消す。

## ローグライトの周回を決める

シードから部屋のつながりを作り、部屋ごとの報酬を候補から選ばせ、周回をまたいで強化と解放を持ち越す。

1. JSON を書き、`Resources/Tuning/run.json` に置く。`map` に層の数 (`layerCount`)・1 層の部屋の数 (`minRooms`・`maxRooms`)・部屋の種類 (`kinds`) を、`rewards` に出す数 (`offerCount`)・珍しさ (`rarities`)・候補 (`candidates`) を、`unlocks` に解放ごとの `id`・`cost`・`requires` を書く。省いた項目は既定値のまま。
2. 部屋の種類と候補の `unlock`・`requires` に、`unlocks` に無い Id を書くと、読むときにその要素の項目の場所付きで断られる。

## JSON の誤りを調べる

Unity を開かずに、キットの JSON を各キットの読み手で読み、誤りを一覧で出す。shooter のキットのデータは調べない。

1. このリポジトリの根で `make check-data` を打つ。shooter のほかのキットの `Resources` と、そのデモの `Resources` を読み、誤りを `error:` の行に 1 件ずつ、ファイル・項目・理由で出す。最後の行が `check-data: 0 errors in <数> folders` なら誤りは無い。1 件でもあれば 0 以外で終わる。
2. ゲームの JSON を調べるなら、ジャンルとフォルダを渡す。ジャンルはキットのフォルダの名前 (`topdown`・`rpg` など) で、知らない名前と無いフォルダは使い方を出して断られる。

   ```sh
   make check-data topdown Assets/MyGame/Resources/MyTopDown
   ```

3. フォルダに無いファイルは、Play と同じくキットのファイルを読み、`note:` の行で知らせるだけで誤りに数えない。`input.json` は Unity の Input System で読むので調べない。

## 配る

- 声の命令を使うゲームは、配る OS ごとに「導入」の 3. を打ってライブラリを入れてからビルドし、`THIRD_PARTY_NOTICES.md` の whisper.cpp のライセンスを添える。
- meshoptimizer を置いたプロジェクトは、配る OS ごとに「導入」の 4. を打ってライブラリを入れてからビルドし、`THIRD_PARTY_NOTICES.md` の meshoptimizer のライセンスを添える。
- ノイズを使うゲームは、`THIRD_PARTY_NOTICES.md` の FastNoise Lite のライセンスを添える。
