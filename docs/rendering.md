# 描画設定

URP の描画設定 (`Assets/Settings` の RP アセットとレンダラー、`ProjectSettings/QualitySettings.asset`) を Low / Medium / High / Ultra の 4 段に分ける。
ゲーム内の品質設定 (core の `GraphicsSettings.QualityLevel`) は、この段の番号を選ぶ。

- 段の並びは Low=0 / Medium=1 / High=2 / Ultra=3。
- 既定の段は、Android・iPhone・WebGL などのモバイルとブラウザ、Server が Low、Standalone とコンソールが High。
- これまで保存された品質番号 1 (旧 PC) は Medium として読まれる。
- 設定値のテストは `Assets/Tests/EditMode/Rendering/` にある。値を変えたら、そこの期待値も直す。

キットを使うゲームは、この描画設定を自分のものに差し替えてよい。ここに書いた値は、このリポジトリの既定である。

## 4 段が変えるもの

| | Low | Medium | High | Ultra |
| --- | --- | --- | --- | --- |
| RP アセット | `Mobile_RPAsset` | `Medium_RPAsset` | `PC_RPAsset` | `Ultra_RPAsset` |
| レンダラー | `Mobile_Renderer` | `Medium_Renderer` | `PC_Renderer` | `Ultra_Renderer` |
| MSAA | 2x | 2x | 4x | 8x |
| 描画倍率 | 0.8 | 1 | 1 | 1 |
| 拡大フィルタ | FSR | — | — | — |
| 影の距離 | 50 m | 80 m | 100 m | 100 m |
| 影のカスケード | 1 段 | 2 段 | 4 段 (6.7% / 20% / 46.7%) | 4 段 (High と同じ) |
| 影の解像度 | 1024 | 2048 | 2048 | 4096 |
| 色調補正 | LDR | HDR | HDR | HDR |
| SSAO | なし | 縮小あり・サンプル少なめ | 縮小なし (今の `PC_Renderer`) | 縮小なし・サンプル多め・ぼかし高品質 |
| 深度テクスチャ | オフ | オン | オン | オン |
| 不透明テクスチャ | オフ | オン | オン | オン |

- アンチエイリアスは RP アセットの MSAA で入れる。カメラ側の SMAA / TAA はゲームがカメラを作る所で決めるので、キットでは触らない。
- 拡大フィルタは描画倍率が 1 より小さい Low でだけ効く。STP は負荷が重いので使わない。
- ファイル名は既存の `.meta` を保つため変えない。`Mobile_*` が Low、`PC_*` が High である。

## Low で深度テクスチャと不透明テクスチャを切る理由

`_CameraDepthTexture` と `_CameraOpaqueTexture` を作ると、URP は毎フレーム画面の大きさのバッファをもう 1 枚ずつ書き、それをシェーダーが読む。
モバイルの GPU はタイルの中で描いた結果をメモリに書き戻さずに済ませることで帯域と電池を節約しているが、このコピーはタイルの外への書き出しと読み直しを強いる。
MSAA を入れていると、深度は解決 (resolve) してからコピーするので、さらに手間が増える。
キットの既定のシーンはどちらのテクスチャも読まないので、Low では切ったままにして帯域を空ける。
Medium / High / Ultra では、ゲームのシェーダーやパーティクルが使う可能性があるので切らない。

## ゲームが Low でも有効にすべき場合

次のどれかを入れたゲームは、Low でも深度テクスチャ・不透明テクスチャを有効にする。切ったままだと、Low でだけ見た目が壊れる (深度は遠いままの値、不透明は灰色や黒になる)。

- 深度テクスチャが要るもの
  - `_CameraDepthTexture` を読むシェーダー (水の深さ、交差の縁取り、デカール、霧など)。
  - ソフトパーティクル (パーティクルのマテリアルの **Soft Particles**)。
  - Shader Graph の **Scene Depth** ノード。
- 不透明テクスチャが要るもの
  - `_CameraOpaqueTexture` を読むシェーダー (屈折、ガラス、熱のゆらぎなど)。
  - Shader Graph の **Scene Color** ノード。

有効にするやり方は 2 つある。

1. 段ごと: `Mobile_RPAsset` の Inspector の **Rendering > Depth Texture** と **Opaque Texture** をオンにする。Low のすべてのカメラに効く。
2. カメラごと: そのテクスチャを読む物を映すカメラだけ、Camera の **Rendering > Depth Texture** / **Opaque Texture** を `On` にする (コードでは `UniversalAdditionalCameraData.requiresDepthTexture` / `requiresColorTexture`)。帯域の増えるカメラを絞れる。

1 にしたときは、`Assets/Tests/EditMode/Rendering/LowTierTests.cs` の期待値も直す。2 は RP アセットを変えないので、テストはそのままでよい。
