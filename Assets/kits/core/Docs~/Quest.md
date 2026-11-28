# Quest

クエストと、その進み具合と、物語のフラグ。会話の選択肢の条件にも同じフラグを使う ([Dialogue](Dialogue.md))。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Quest`
- 境界のテスト: `Tests/EditMode/Core/GameKitBoundaryTests.Quest.cs`

| まとまり | 型 |
| --- | --- |
| クエストの表 | `QuestSpec`・`QuestDefinition`・`QuestObjective`・`QuestJson` |
| 進み具合 | `QuestJournal`・`QuestProgress`・`QuestStatus`・`QuestRefusal` |
| 物語のフラグ | `StoryFlags`・`StoryFlagRules`・`StoryFlagCondition`・`StoryFlagChange` |
| 保存 | `QuestSave`・`QuestSaveData` |

## クエストの表 (`QuestJson`)

```json
{
  "objectiveKinds": ["collect", "defeat", "reach", "talk", "fish"],
  "quests": [
    {
      "id": "wolves",
      "nameKey": "quest.wolves",
      "prerequisites": ["first-steps"],
      "rewardKeys": ["reward.gold.small"],
      "autoComplete": true,
      "objectives": [
        { "id": "hunt", "kind": "defeat", "target": "wolf", "count": 3 },
        { "id": "pelts", "kind": "collect", "count": 2 }
      ]
    }
  ]
}
```

| 項目 | 既定 | 意味 |
| --- | --- | --- |
| `objectiveKinds` | `collect`・`defeat`・`reach`・`talk` (`QuestSpec.DefaultObjectiveKinds`) | 目的の種類のキー。ゲームが自分の種類を足すときはここに書く。書くと既定を置き換える |
| `quests[].id` | 要る | クエストの Id |
| `quests[].nameKey` | 空 | 表示名の文言のキー |
| `quests[].prerequisites` | 空 | すべてを終えていれば受けられる前のクエストの Id。表に無い Id と輪は読み込みで断る |
| `quests[].rewardKeys` | 空 | 報酬のキー。中身はゲームが `QuestJournal.Completed` で引いて渡す |
| `quests[].autoComplete` | `true` | 偽なら目的を数え終えても進行中のままにし、ゲームが `Complete` を呼ぶ |
| `objectives[].id` | 要る | クエストの中で一意な目的の Id |
| `objectives[].kind` | 要る | `objectiveKinds` のどれか |
| `objectives[].target` | 空 (相手を問わない) | 数える相手のキー |
| `objectives[].count` | `1` | 目標の数 |

## 進み具合 (`QuestJournal`)

- `Accept`・`Complete`・`Fail`・`Advance` は断った理由を `QuestRefusal` で返す。
- `Report(kind, target, amount)` は進行中のクエストのうち種類と相手が合う目的をすべて進め、進めた目的の数を返す。数は目標で止まる。
- 失敗したクエストは受け直せない。

## 物語のフラグ (`StoryFlags`・`StoryFlagRules`)

フラグはキーと整数の値で、立てていないフラグは `0` と読む。`0` を入れると忘れる。

比べ方と変え方はキーで引き、`StoryFlagRules.WithComparison`・`WithOperation` でゲームが足せる (同じキーなら置き換える)。

| 比べ方 | 意味 | 変え方 | 意味 |
| --- | --- | --- | --- |
| `equal`・`notEqual` | 等しい・等しくない | `set` | 値にする |
| `atLeast`・`atMost` | 以上・以下 | `add` | 足す (int の端で止まる) |
| `greater`・`less` | より大きい・より小さい | | |

条件の既定は `atLeast` と `1`、変え方の既定は `set` と `1` なので、フラグのキーだけを書くと「立っている」「立てる」になる。

## 保存 (`QuestSave`)

`QuestSave.ToJson(journal, flags)` が受けたクエスト・目的ごとの数・フラグを `SaveJson` の形で書き、`QuestSave.FromJson` が読んで `QuestSaveData` を返す (読めなければ `null` と理由)。

```json
{"version":1,"quests":[{"questId":"wolves","status":"active","counts":{"hunt":2,"pelts":0}}],"flags":{"metElder":1}}
```

`QuestSaveData.ToJournal(spec)` で戻すとき、表に無いクエストと目的の保存は捨て、数は今の目標で止める。
