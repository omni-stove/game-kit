# 描画設定

## 段の値を変える

1. `Assets/Settings` の RP アセットかレンダラーを Inspector で変える (Low は `Mobile_*`、High は `PC_*`)。
2. `Assets/Tests/EditMode/Rendering/` の期待値を同じ値に直す。

## Low でも深度テクスチャ・不透明テクスチャを使う

`_CameraDepthTexture`・`_CameraOpaqueTexture` を読むシェーダー、ソフトパーティクル、Shader Graph の **Scene Depth**・**Scene Color** を入れたゲームは、Low ではそのテクスチャが切れているので、次のどちらかで有効にする。

1. 段ごと: `Mobile_RPAsset` の **Rendering > Depth Texture**・**Opaque Texture** をオンにし、`Assets/Tests/EditMode/Rendering/LowTierTests.cs` の期待値も直す。
2. カメラごと: その物を映すカメラだけ、Camera の **Rendering > Depth Texture**・**Opaque Texture** を `On` にする。
