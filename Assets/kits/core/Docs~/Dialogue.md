# Dialogue

節と選択肢で分かれる会話と、それを進める役。選択肢の条件と変える値は [Quest](Quest.md) の物語のフラグを使う。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Dialogue`
- 境界のテスト: `Tests/EditMode/Core/GameKitBoundaryTests.Dialogue.cs`

| まとまり | 型 |
| --- | --- |
| 会話の表 | `DialogueSpec`・`DialogueDefinition`・`DialogueNode`・`DialogueChoice`・`DialogueJson` |
| 進める役 | `DialogueRunner`・`DialogueRefusal` |

## 会話の表 (`DialogueJson`)

文はキーで持ち、文言は持たない。文言はゲームが言語ごとにキーから引く。

```json
{
  "dialogues": [
    {
      "id": "king",
      "start": "greet",
      "nodes": [
        {
          "id": "greet", "speakerKey": "speaker.king", "lineKey": "line.king.greet", "next": "bye",
          "choices": [
            { "lineKey": "choice.king.weather", "next": "bye" },
            {
              "lineKey": "choice.king.dragon", "next": "dragon",
              "conditions": [{ "flag": "heardRumor" }],
              "changes": [{ "flag": "askedKing" }, { "flag": "favor", "operation": "add", "value": 2 }]
            }
          ]
        },
        { "id": "dragon", "speakerKey": "speaker.king", "lineKey": "line.king.dragon", "next": "bye" },
        { "id": "bye", "speakerKey": "speaker.king", "lineKey": "line.king.bye" }
      ]
    }
  ]
}
```

| 項目 | 既定 | 意味 |
| --- | --- | --- |
| `dialogues[].id` | 要る | 会話の Id |
| `dialogues[].start` | 最初の節 | 始める節の Id |
| `nodes[].id` | 要る | 会話の中で一意な節の Id |
| `nodes[].speakerKey` | 空 (地の文) | 話し手のキー |
| `nodes[].lineKey` | 要る | 文のキー |
| `nodes[].next` | 空 (終わる) | 選べる選択肢が無いときに進む節 |
| `choices[].lineKey` | 要る | 選択肢の文のキー |
| `choices[].next` | 空 (終わる) | 選んだときに進む節 |
| `choices[].conditions[]` | 無し | すべてを満たすときだけ出す。`flag`・`comparison` (既定 `atLeast`)・`value` (既定 `1`) |
| `choices[].changes[]` | 無し | 選んだときに書いた順に変える。`flag`・`operation` (既定 `set`)・`value` (既定 `1`) |

表に無い節へ進む `next` と、知らない比べ方・変え方のキーは読み込みで断る。ゲームが足したキーを使うときは、`DialogueJson.Parse` に同じ `StoryFlagRules` を渡す。

## 進める役 (`DialogueRunner`)

- `Current` が今の節 (終えていれば `null`)、`Choices` が今のフラグで出せる選択肢。
- `Choose(index)` は `Choices` の中の番号で選び、フラグを変えてその選択肢の `next` へ進む。
- `Advance()` は選べる選択肢が無い節で `next` へ進む。選べる選択肢があれば `ChoiceRequired` で断る。
- 節に入ると `NodeEntered`、終わると `Finished` を知らせる。
