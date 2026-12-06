# Shooter Kit (`com.omnistove.game-kit.shooter`)

一人称・三人称のシューターのゲームの進行だけを持つ UPM パッケージ。画面・文言・見た目・音・武器やルールの中身は各ゲームが入れる。

## 導入

1. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にし、`Packages/packages-lock.json` もコミットする。

   ```json
   "com.omnistove.game-kit.shooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shooter#v0.2.0"
   ```

2. **Edit > Project Settings > Player > Active Input Handling** を `Input System Package (New)` か `Both` にする。
3. テストも回すなら、manifest に `"testables": ["com.omnistove.game-kit.shooter"]` を足す。
4. EOS を使うなら `com.playeveryware.eos` を入れる。

## ゲームの中身をつなぐ

1. `make game-content` (か **Shooter > Create Game Content**) で入口のアセット `GameContent` を作り、欄に自分のデータを入れる。
2. `make audit-replacements` で入れ忘れを点検する。
