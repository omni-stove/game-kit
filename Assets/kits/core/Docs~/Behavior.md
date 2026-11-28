# Behavior

文字列のキーで値を持つ黒板、JSON で組むビヘイビアツリー、状態をキーで持つステートマシン。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Behavior`
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Behavior.cs`・`Tests/EditMode/Core/GameKitBoundaryTests.Behavior.cs`
- 動きのテスト: `Tests/EditMode/Core/Behavior`

| まとまり | 型 |
| --- | --- |
| 黒板 | `Blackboard`・`BlackboardValue`・`BlackboardValueKind` |
| 木の定義と JSON | `BehaviorTreeSpec`・`BehaviorNodeSpec`・`BehaviorNodeKind`・`BehaviorParallelPolicy`・`BehaviorArgs`・`BehaviorTreeJson` |
| 木の実行 | `BehaviorTree`・`BehaviorHandlers`・`BehaviorContext`・`BehaviorStatus`・`BehaviorRandom` |
| ステートマシン | `StateMachine<TState>` |

既存の入り口 (シューターの `EnemyBrain` など) にはまだつないでいない。

## 黒板

`Blackboard` は文字列のキーに `Bool`・`Int`・`Float`・`Text` の値を 1 つずつ持つ。キーは大文字と小文字を分け、空白だけのキーは断る。

- `GetBool(key, fallback)` などは、キーが無ければ既定値を返し、型が違えばキーを添えて `InvalidOperationException` で断る。取り違えを既定値で隠さないため。
- `Int` は `GetFloat` でも読める。
- 黒板は木の外から渡せるので、ゲームが毎刻み値を書き込み、木はそれを読む。2 つの木で 1 つの黒板を分け合ってもよい。

## ビヘイビアツリー

### JSON

1 つのファイルに `trees` の配列で木を並べ、`id` で引く。`id` が重なると断る。

```json
{
  "trees": [
    {
      "id": "guard",
      "ticksPerSecond": 10,
      "maxTicksPerAdvance": 5,
      "root": {
        "type": "Selector",
        "children": [
          {
            "type": "Sequence",
            "children": [
              { "type": "Condition", "key": "sees-target", "args": { "range": 12 } },
              { "type": "Action", "key": "attack" }
            ]
          },
          {
            "type": "Sequence",
            "children": [
              { "type": "Action", "key": "patrol" },
              { "type": "Wait", "seconds": 1.5, "randomSeconds": 0.5 }
            ]
          }
        ]
      }
    }
  ]
}
```

| 項目 | 既定 | 中身 |
| --- | --- | --- |
| `id` | (必ず書く) | 木の Id |
| `ticksPerSecond` | `10` (`BehaviorTreeSpec.DefaultTicksPerSecond`) | 1 秒に回す刻みの数。待ち時間の秒はこれで刻みの数に直す |
| `maxTicksPerAdvance` | `5` (`BehaviorTreeSpec.DefaultMaxTicksPerAdvance`) | `Advance` が 1 度に回す刻みの上限 |
| `root` | (必ず書く) | 根の節 |

節は `type` で種類を決め、種類ごとに書ける項目が決まっている。ほかの項目を書くと断る。

| `type` | 項目 | 動き |
| --- | --- | --- |
| `Sequence` (順に) | `children` (1 つ以上) | 子を順に回す。失敗した子で失敗、全部成功で成功 |
| `Selector` (選ぶ) | `children` (1 つ以上) | 子を順に回す。成功した子で成功、全部失敗で失敗 |
| `Parallel` (並べる) | `children` (1 つ以上)・`succeedOn` (`All`)・`failOn` (`One`) | 終わっていない子を毎刻み全部回す。`All` は全部の子、`One` は 1 つの子で決まる。同じ刻みで両方満ちたら失敗。全部終わってもどちらも満たさなければ失敗。決まったら実行中の子を打ち切る |
| `Condition` (条件) | `key`・`args` | ゲームが `AddCondition` で足した扱い手を引き、真で成功、偽で失敗 |
| `Action` (行動) | `key`・`args` | ゲームが `AddAction` で足した扱い手を引き、その返す状態をそのまま返す |
| `Wait` (待ち時間) | `seconds`・`randomSeconds` (`0`) | `seconds` を刻みに切り上げた数 (と `randomSeconds` の刻みまでの乱数) だけ実行中を返し、次の刻みで成功 |
| `Repeat` (繰り返し) | `child`・`count` (書かなければ止まらない) | 子が成功するたびに数え、`count` 回で成功。子が失敗したら失敗。子が 1 回終わるごとに刻みを返す |
| `Invert` (逆にする) | `child` | 子の成功と失敗を入れ替える。実行中はそのまま |

- `args` は文字列・数・真偽だけを持つ object。整数は `Int`、小数は `Float` になる。扱い手は `BehaviorArgs` で受け取り、同じキーの扱い手を値だけ変えて使い回す。
- `count` に `0` は書けない。止まらない繰り返しは `count` を書かない。
- 誤りは `TuningJsonException` で、`Item` に `trees[0].root.children[1].seconds` のような項目のパスを入れて断る。
- 入れ子の上限は `BehaviorTreeJson.MaxDepth` (64)。節 1 段で object と `children` の配列の 2 段を使う。

### 回し方

```csharp
var handlers = new BehaviorHandlers();
handlers.AddCondition("sees-target", (context, args) => context.Blackboard.GetFloat("target-distance", float.MaxValue) <= args.GetFloat("range", 10f));
handlers.AddAction("attack", (context, args) => BehaviorStatus.Success);
handlers.AddAction("patrol", (context, args) => BehaviorStatus.Running, (context, args) => { /* 打ち切られたときの後始末 */ });

var spec = BehaviorTreeJson.Parse(text, "behavior-trees.json")[0];
var tree = new BehaviorTree(spec, handlers, blackboard, seed);
tree.Advance(deltaSeconds); // 経った秒の分だけ決まった刻みで回す。固定の刻みで呼ぶなら tree.Tick()
```

- 木を作るときに、木が使うキーの扱い手が全部足してあるかを確かめ、足りないキーを全部挙げて `ArgumentException` で断る。通らない枝の書き忘れも見つけるため。
- 実行中の節は次の刻みでその節から続ける。条件を毎刻み見直したいときは、条件と行動を `Parallel` で並べる。
- 根が成功か失敗を返したら、次の刻みは根から始め直す。`Reset` は実行中の行動を打ち切って根から始め直させる。
- 乱数は `BehaviorRandom` で、種が同じならどの実行環境でも同じ並びになる。扱い手も `context.Random` を使えば同じ結果になる。

## ステートマシン

`StateMachine<TState>` は状態をキー (文字列や列挙) で持つ。比べ方は `IEqualityComparer<TState>` で変えられる。

```csharp
var machine = new StateMachine<string>();
machine.AddState("idle", enter: null, tick: Look, exit: null);
machine.AddState("chase", StartRunning, Chase, StopRunning);
machine.AddState("dead");
machine.AddTransition("idle", "chase", () => blackboard.GetBool("sees-target", false));
machine.AddTransition("chase", "idle", () => machine.TicksInState >= 30);
machine.AddAnyTransition("dead", () => health.IsDead);
machine.Start("idle");
machine.Tick();
```

- `Tick` はまず移る条件を見る。どの状態からでも移る条件 (`AddAnyTransition`) を先に、次に今の状態の条件を足した順に見て、最初に満ちた先へ移る (出る、入る)。そのあと今の状態の毎回の扱い手を呼ぶ。
- 1 刻みで移るのは 1 度だけ。どの状態からでも移る条件は、移り先に今いるときは見ない。
- `TicksInState` は今の状態で毎回の扱い手を呼んだ数で、入った直後は 0。
- 扱い手と移る条件の中から `ChangeTo` を呼ぶと断る。状態は移る条件で替える。
