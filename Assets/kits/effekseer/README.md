# Game Kit Effekseer (`com.omnistove.game-kit.effekseer`)

Effekseer で作ったエフェクトを、Game Kit のエフェクトの欄からプレハブと同じように出すための UPM パッケージ。

## 導入

1. `Packages/manifest.json` の `dependencies` に、先に Game Kit の core を足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. 同じ `dependencies` に Effekseer for Unity を足す。`#` の後ろの版は、このリポジトリの `Packages/manifest.json` と同じものにする。

   ```json
   "org.effekseer.effekseerforunity": "https://github.com/effekseer/EffekseerForUnity_Release.git?path=Assets/Effekseer#1808"
   ```

3. 同じ `dependencies` にこのキットを足す。

   ```json
   "com.omnistove.game-kit.effekseer": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/effekseer#v0.1.0"
   ```

4. URP のプロジェクトでは、使うレンダラー (`Assets/Settings` の `*_Renderer`) の Inspector で `Add Renderer Feature` を押し、Effekseer の Renderer Feature を足す。足さないとエフェクトが描かれない。

## エフェクトを出す

1. Effekseer で作った `.efkefc` を、使う画像や音と一緒に `Assets` の下へ入れる。
2. `Assets > Create > GameKit > Effekseer Effect` でアセットを作り、Inspector の `Effect` に 1 で入れたエフェクトを入れる。速さは `Speed`、大きさは `Scale`、色は `Color`、消すまでの秒数の上限は `Max Lifetime` で変える。
3. エフェクトを出すコンポーネントの欄 (プレハブを入れる欄と同じところ) の `Asset` に、2 で作ったアセットを入れる。

## 見本を並べる

1. `Window > Package Manager` で Effekseer を選び、`Samples` があれば `Import` を押す。
2. `Tools > Game Kit > Effekseer Demo > Build Scene` を選ぶ。`Assets/GameKitEffekseerDemo/EffekseerDemo.unity` と、その隣の `Effects` に見本ごとのアセットができる。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Effekseer.Editor.EffekseerDemoBuilder.Build -effekseerDemoScenePath Assets/GameKitEffekseerDemo/EffekseerDemo.unity` で組む。
3. 組んだシーンで Play する。見本のエフェクトが並んで、終わるたびに出し直され、出すたびに Console に `[Effekseer]` の行が出る。

## 配る

- Effekseer のエフェクトを出すゲームは、`THIRD_PARTY_NOTICES.md` の Effekseer のライセンスを添える。
