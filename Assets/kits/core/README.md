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

4. URP のプロジェクトで放射状ブラーを使うなら、`Tools > Game Kit > Install Radial Blur Feature` を選ぶ。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Runtime.Universal.Editor.RadialBlurFeatureInstaller.InstallAll` で付ける。付けた先が Console に `[RadialBlur]` の行で出る。
5. 2D の画像を使うなら、`Assets > Create > Game Kit > Sprite Import Settings` で設定を作り、Inspector で画像を置くフォルダを足す。そのフォルダに入れた画像は、Inspector で決めた設定で取り込まれる。設定を作る前から置いてあった画像は、フォルダを右クリックして `Reimport` を選ぶ。
6. フォルダの画像を 1 枚のアトラスにまとめるなら、`Tools > Game Kit > Build Sprite Atlases` を選ぶ。画像を足したり消したりしたら、もう一度選んで作り直す。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Editor.SpriteAtlasBuilder.BuildAll` で作る。作ったアトラスが Console に `[SpriteAtlas]` の行で出る。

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

## 壊れる建物を置く

撃たれたり爆発に巻き込まれたりすると部品ごとに壊れ、支えを失った部品が崩れ落ちる建物を置く。

1. 建物の根の GameObject に `Add Component` から `Destructible Structure` を足し、`Destruction Enabled` に印を付ける。
2. 部品にする子の GameObject それぞれに当たり判定と `Destructible Piece` を足し、`Index` に 0 から部品の数 - 1 までを重ならないように振る。地面に接する部品は `Grounded` に印を付け、硬くする部品は `Max Health` を上げる。
3. 破片の見た目や数を変えるなら、シーンに空の GameObject を置いて `Debris Pool` を足し、Inspector で `Debris Prefab`・`Capacity`・`Lifetime` を決めて、建物の `Debris Pool` に入れる。入れなければ、Play 中に仮の箱の破片を出すものが作られる。
4. Play して、ジャンルのキットの武器や爆発で部品を壊す。壊れた部品と崩れた部品が Console に `[Destruction]` の行で出る。

## 配る

- 声の命令を使うゲームは、配る OS ごとに「導入」の 3. を打ってライブラリを入れてからビルドし、`THIRD_PARTY_NOTICES.md` の whisper.cpp のライセンスを添える。
