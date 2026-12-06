# Arena Robot Battle Kit (`com.omnistove.game-kit.arena`)

パーツを組んだ小さなロボットが閉じた場で撃ち合うキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.arena": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/arena#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Arena > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Arena.Editor.SceneBuilder.Build` で組み、保存先を `-arenaScenePath Assets/....unity` で替えられる。
2. Play して、移動 (WASD・左スティック)・ジャンプ (Space・South)・空中ダッシュ (Shift・East)・銃 (J・West)・ボム (K・North)・子機 (L・右ショルダー) で相手を撃つ。相手は動かない。
3. どちらかの体力が 0 になるか時間切れで決着したら、Enter (Start) でもう一度遊ぶ。

## 差し替える

1. 機体とステージは、ブートストラップの欄に `robots.json` と `stages.json` の id を入れて選ぶ。
2. 見た目と音は、ブートストラップの欄に入れる。機体ごとの見た目は、機体の id と並べて入れる。
3. 相手を動かすときは `IOpponentDriver` を持つコンポーネントをブートストラップと同じ GameObject に置くか、`Bootstrap.Opponent` に入れる。
4. ステージを替えたら、シーンを組み直す。

以下はキットの JSON や部品を使って自分で組むときの手順。

1. `Resources/Arena/` の JSON を書き換える。ステージは `stages.json` の `stages` に、広さ (`width`・`depth`)・2 機の出る位置 (`spawns` の `[x, z]`)・障害物の箱 (`obstacles` の `center`・`size`) を書く。
2. 試合は 5 つの JSON を `ContentJson.Read(tuning, parts, robots, stages, behaviors, problems)` で読み、`new Game(content, 1 機目の機体の id, 2 機目の機体の id, ステージの id)` を `Start` してから、毎フレーム `Step(1 機目の InputFrame, 2 機目の InputFrame, 秒)` を呼ぶ。読めなかったファイルの理由は `problems` に入るので、ログに出す。決着は `Ended` と `Winner` で受け取る。以下の 4〜7 は `Game` を使わずに部品を組むときの手順。
3. AI に動かす機体は `new Brain(game, 機体の id (Game.FirstId か Game.SecondId), 種)` を作り、毎フレーム `Think(秒)` が返す InputFrame を `Step` に渡す。同じ種なら同じ動きになる。思考の木は `behaviors.json` の `trees` に、`Brain` の定数にある条件・行動のキーと引数で書き、機体ごとに `robots.json` の `behaviorId` で選ぶ。
4. 機体の能力は `RobotStatsComposer.Compose(loadout, parts, spec.BaseStats)` に機体の `Loadout`・パーツの一覧・`tuning.json` の `baseStats` を渡して作る。
5. 撃つスロットごとに `new ShotEmitter(stats.ShotOf(slot), robotId)` を持ち、毎フレーム `Tick` に引き金・銃口・狙う向きを渡す。出た `Projectile` は毎フレーム `Advance(dt, 相手の RobotCapsule)` で動かし、`TryHit` が返す `ShotHit` の `Damage` を体力に、`DownPower` をダウン値に当てる。撃ち方を足すときは `parts.json` の `shot` に `kind` (`straight` / `homing` / `arc` / `placed` / `pod`) と値を書く。
6. 転倒は機体ごとに `new DownMeter(spec, stats.DownResistance)` を持ち、被弾で `Hit(shot.DownPower)`、毎フレーム `Tick(秒)` を呼ぶ。上限・減衰・転倒秒数・起き上がり無敵の秒数は `tuning.json` の `downMax`・`downDecayPerSecond`・`downedSeconds`・`getUpInvulnerableSeconds` で決まる。`Hit` が `Missed` を返した弾はダメージも与えない。
7. 機体は `new Robot(id, stats, spec, world, position, facing)` で作り、毎フレーム `Step(input, deltaSeconds, candidates)` に入力と、相手の `AsCandidate()` の一覧を渡す。
8. 組み替え画面を出すには、`OwnedPartsJson.OpenSaves(storage, backupSpec, parts, log)` で開いたセーブから `OwnedPartsJson.TryLoad` で所持を読み、無ければ `Resources/Arena/starter.json` を `OwnedPartsJson.ParseStarter` で読む。`new LoadoutEditor(owned, parts, spec.BaseStats)` を `ArenaSignals.Loadout` に出す。
9. シーンに `LoadoutScreen` を置いて `Use(文の表, セーブ)` を呼ぶ。上下でスロット、左右でパーツを替え、Enter で決めると能力を `ArenaSignals.LocalRobot` に出して所持を書き、Esc で決めた組に戻す。
10. 勝ち抜き戦は `Resources/Arena/tournament.json` の `rounds` に、戦う順に相手の `robotId`・ステージの `stageId`・勝ったときにもらう `rewardPartId` (無くてよい) を書き、`TournamentJson.Parse(text, name, content)` で読む。
11. 進み具合は `TournamentJson.OpenSaves(storage, backupSpec, tournament, log)` で開いたセーブから `TournamentJson.TryLoad` で読み、無ければ `new TournamentProgress(tournament)` から始める。`Current` の相手とステージで試合をし、勝てば `Win(所持)`、負けか引き分けなら `Lose(所持)` を呼ぶ。返った結果を `TournamentJson.SaveResult(所持のセーブ, 進み具合のセーブ, 結果)` で書き、`MessageKey` で文の表を引いて出す。`Progress.IsChampion` になれば優勝。

## 確かめる

- `dotnet test dotnet/Arena.Core.Tests`
- Unity の Test Runner の EditMode で `Arena.Core.Tests`・`Arena.Tests`
