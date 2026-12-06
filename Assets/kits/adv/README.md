# Adventure Kit (`com.omnistove.game-kit.adv`)

アドベンチャーのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.adv": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/adv#v0.1.0"
```

## 調査・対決・結末の段階を使う

`Bootstrap` に遊ばせるなら、章に `"type": "investigation"`・`"confrontation"`・`"ending"` の段階を書くだけでよい。

自分で事件を読んで `Bootstrap.Begin` に渡すときは、`Bootstrap` と同じ段階の種類を渡す。

```csharp
var content = CaseContentJson.Read(readText, stageTypes: Bootstrap.StageTypes);
```

## 調査と対決の画面を替える

1. `InvestigationView`・`ConfrontationView`・`MenuView` を継いだ部品を Prefab にし、`Bootstrap` の同じ名前の欄に入れる。空の欄はキットの仮の部品が描く。
2. 一覧の見出しや推理の「答えを出す」の文は、`Bootstrap` の Keys の欄のキーで引く。ゲームの文の表にそのキーを足し、`Bootstrap.Use(TextLookup)` で表を渡す。

## 遊ぶ

- 調査: ← → か ↑ ↓ で調べる所を指し、Enter で調べる。調べた所には印が付く。Tab で移動・話を聞く・証拠品の一覧を開き、E で証拠品の一覧を開く。
- 対決: ← → で証言の文を前後に送り、X で揺さぶる。E で証拠品の一覧を開き、Enter でその証拠品を突き付ける。間違えると右上のゲージが減る。
- 推理: ↑ ↓ で空欄を選び、Enter で候補の一覧を開いて埋める。空欄の下の行で Enter を押すと答えを出す。
- ゲージが尽きたら Enter で証言の最初からやり直す。
- 一覧は Esc で 1 つ前に戻る。
