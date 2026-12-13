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

## 配る

- 声の命令を使うゲームは、配る OS ごとに「導入」の 3. を打ってライブラリを入れてからビルドし、`THIRD_PARTY_NOTICES.md` の whisper.cpp のライセンスを添える。
