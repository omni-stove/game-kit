# Adventure Kit (`com.omnistove.game-kit.adv`)

アドベンチャーのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.adv": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/adv#v0.1.0"
```

## 調査の段階を使う

章に `"type": "investigation"` の段階を書くなら、事件を読むときに調査の段階の種類を足して渡す。

```csharp
var content = CaseContentJson.Read(readText, stageTypes: StageTypeSet.Default.With(new InvestigationStageType()));
```
