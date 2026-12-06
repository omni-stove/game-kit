# Arena Robot Battle Kit (`com.omnistove.game-kit.arena`)

パーツを組んだ小さなロボットが閉じた場で撃ち合い、勝ち抜き戦を進むキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.arena": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/arena#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Arena > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Arena.Editor.SceneBuilder.Build` で組み、保存先を `-arenaScenePath Assets/....unity` で替えられる。
2. Play すると、パーツの組み替え画面が出る。上下の矢印キーでスロットを、左右の矢印キーでパーツを替え、Enter で決めると勝ち抜き戦の次の相手との試合が始まる。Esc で決めてあった組に戻る。
3. 試合では、移動 (WASD・左スティック)・ジャンプ (Space・South)・空中ダッシュ (Shift・East)・銃 (J・West)・ボム (K・North)・子機 (L・右ショルダー) で相手を撃つ。相手は AI が動かす。
4. どちらかの体力が 0 になるか時間切れで決着したら、Enter (Start) で組み替え画面に戻る。勝てば次の相手に進み、その回の報酬のパーツが組み替え画面で選べるようになる。負けか引き分けなら同じ相手ともう一度戦う。
5. 最後の相手に勝つと優勝になり、次の試合は最初の相手から始まる。
6. 持っているパーツと進み具合は、組みを決めたときと決着したときに書かれ、Play を止めて入り直しても続きから遊べる。最初から遊ぶときは、Play を止めて `Application.persistentDataPath` の `saves` フォルダにある `arena-parts` と `arena-tournament` で始まるファイルを消す。

## オンラインで対戦する

1. `Tools > Game Kit > Arena > Build Scene` で組んだシーンを Build Profiles のシーンに入れてビルドする。
2. 部屋を立てる側は、ビルドを `-arenaHost` を付けて起動する。macOS なら `open -n <ビルド>.app --args -arenaHost`。ポートは 7790 で、`-arenaPort 8000` のように付けると替わる。入ってくる接続を受け付けるか聞かれたら許可する。
3. 入る側は、ビルドを `-arenaJoin <部屋を立てた機械のアドレス>` を付けて起動する。同じ機械で 2 つ立てるなら `-arenaJoin 127.0.0.1`。部屋を立てた側とポートをそろえる。
4. 両方で組み替え画面の Enter で組を決める。部屋を立てた側は相手を待ち、入った側は部屋に入り、そろうと試合が始まる。部屋を立てた側が青の機体、入った側が赤の機体を動かす。
5. 待っている間に Enter (Start) を押すと、待つのをやめて組み替え画面に戻る。入った側の組に部屋を立てた側の JSON に無いパーツや機体があると、入った側が組み替え画面に戻り、部屋を立てた側は次の相手を待つ。部屋を立てた側の組やステージが入った側の JSON に無いときと、試合の途中で接続が切れたときは、両方が組み替え画面に戻る。
6. 決着すると両方の画面に同じ側の勝ちが出る。Enter (Start) で組み替え画面に戻り、部屋を立てた側から先に組を決め直すと、同じ相手ともう一度対戦する。対戦の勝ち負けは勝ち抜き戦に数えない。

## 差し替える

1. 機体の見た目は、ブートストラップの欄に `robots.json` の id を入れて選ぶ。手元の機体の能力は、組み替え画面で決めたパーツで決まる。
2. 見た目と音は、ブートストラップの欄に入れる。機体ごとの見た目は、機体の id と並べて入れる。
3. 相手を AI でなく別の入力で動かすときは、`IOpponentDriver` を持つコンポーネントをブートストラップと同じ GameObject に置くか、`Bootstrap.Opponent` に入れる。
4. 組み替え画面を自分の画面に替えるときは、シーンの `Loadout` を消し、`ArenaSignals.Loadout` を購読して出す。決めた組の能力を `ArenaSignals.LocalRobot` に出すと試合が始まる。
5. 試合の結果を画面に出すときは、`Bootstrap.RoundDecided` を購読し、受け取った結果の `MessageKey` で文の表を引く。
6. ステージや勝ち抜き戦の最初の回を替えたら、シーンを組み直す。
7. 対戦を自分の画面から始めるときは、組み替えの間に `Bootstrap.StartOnline(NetRequest.Host(ポート))` か `Bootstrap.StartOnline(NetRequest.Join(アドレス, ポート))` を呼ぶか、`Bootstrap.OnlineRequest` に入れてから組み替え画面で組を決めさせる。決着は `Bootstrap.OnlineDecided` で、決着の前に切れた理由は `Bootstrap.OnlineClosed` で受け取り、`NetReasons` のキーで文の表を引く。対戦のステージ・送る速さ・表示の遅れは、ブートストラップの欄で替える。

以下はキットの JSON を書き換えるか、部品を使って自分で組むときの手順。

1. `Resources/Arena/` の JSON を書き換える。ステージは `stages.json` の `stages` に、広さ (`width`・`depth`)・2 機の出る位置 (`spawns` の `[x, z]`)・障害物の箱 (`obstacles` の `center`・`size`) を書く。
2. 勝ち抜き戦は `tournament.json` の `rounds` に、戦う順に相手の `robotId`・ステージの `stageId`・勝ったときにもらう `rewardPartId` (無くてよい) を書く。最初に持っているパーツと組は `starter.json` の `parts` と `loadout` に書く。
3. 試合は 5 つの JSON を `ContentJson.Read(tuning, parts, robots, stages, behaviors, problems)` で読み、`new Game(content, 1 機目の機体の id, 2 機目の機体の id, ステージの id)` を `Start` してから、毎フレーム `Step(1 機目の InputFrame, 2 機目の InputFrame, 秒)` を呼ぶ。1 機目を組んだパーツで出すときは、最後に能力 (`RobotStats`) を足す。読めなかったファイルの理由は `problems` に入るので、ログに出す。決着は `Ended` と `Winner` で受け取る。以下の 6〜9 は `Game` を使わずに部品を組むときの手順。
4. AI に動かす機体は `new Brain(game, 機体の id (Game.FirstId か Game.SecondId), 種)` を作り、毎フレーム `Think(秒)` が返す InputFrame を `Step` に渡す。同じ種なら同じ動きになる。思考の木は `behaviors.json` の `trees` に、`Brain` の定数にある条件・行動のキーと引数で書き、機体ごとに `robots.json` の `behaviorId` で選ぶ。
5. 勝ち抜き戦を自分で回すときは、`TournamentJson.Parse(text, name, content)` で並びを、`OwnedPartsJson.ParseStarter` で最初の所持を読み、`new Career(content, 並び, 所持, 進み具合)` を作る。`OpenLoadout` が返す `LoadoutEditor` で組みを決めたら `Equip(editor.Owned)` を呼び、`StartRound(手元の機体の id)` が返す `Game` で試合をして、決着の `Winner` を `Finish` に渡す。セーブは `OwnedPartsJson.OpenSaves` と `TournamentJson.OpenSaves` で開き、読むときは `TryLoad`、決着の後は `TournamentJson.SaveResult(所持のセーブ, 進み具合のセーブ, 結果)` で書く。
6. 機体の能力は `RobotStatsComposer.Compose(loadout, parts, spec.BaseStats)` に機体の `Loadout`・パーツの一覧・`tuning.json` の `baseStats` を渡して作る。
7. 撃つスロットごとに `new ShotEmitter(stats.ShotOf(slot), robotId)` を持ち、毎フレーム `Tick` に引き金・銃口・狙う向きを渡す。出た `Projectile` は毎フレーム `Advance(dt, 相手の RobotCapsule)` で動かし、`TryHit` が返す `ShotHit` の `Damage` を体力に、`DownPower` をダウン値に当てる。撃ち方を足すときは `parts.json` の `shot` に `kind` (`straight` / `homing` / `arc` / `placed` / `pod`) と値を書く。
8. 転倒は機体ごとに `new DownMeter(spec, stats.DownResistance)` を持ち、被弾で `Hit(shot.DownPower)`、毎フレーム `Tick(秒)` を呼ぶ。上限・減衰・転倒秒数・起き上がり無敵の秒数は `tuning.json` の `downMax`・`downDecayPerSecond`・`downedSeconds`・`getUpInvulnerableSeconds` で決まる。`Hit` が `Missed` を返した弾はダメージも与えない。
9. 機体は `new Robot(id, stats, spec, world, position, facing)` で作り、毎フレーム `Step(input, deltaSeconds, candidates)` に入力と、相手の `AsCandidate()` の一覧を渡す。
10. 対戦を `Bootstrap` を使わずにつなぐときは、部屋を立てる側が `new HostSession(transport, content, 機体の id, Loadout, ステージの id, settings)` の `Open(アドレス, ポート)` を、入る側が `new GuestSession(transport, content, 機体の id, Loadout, settings)` の `Join(アドレス, ポート)` を呼び、両方とも毎フレーム `Update(手元の InputFrame, 秒)` を呼ぶ。`transport` は `new UdpMatchTransport(NetSettings.TransportOptions())` にする。部屋を立てた側は `Game` をそのまま、入った側は `View` の機体と弾を表示する。決着は両方の `Ended` で受け取る。

キットの JSON を書き換えずにゲームの JSON を使うときは、Demo サンプルを手本にする。

1. Package Manager で Arena Robot Battle Kit の Samples から Demo を Import する。
2. `Tools > Game Kit > Arena Demo > Build Scene` でシーンを組み、Play する。キットよりパーツが 1 つ (誘導する銃) と相手が 1 体多く、2 回戦でその相手に勝つとその銃が手に入る。
   コマンドラインからは `-batchmode -quit -executeMethod Arena.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-arenaDemoScenePath Assets/....unity` で替えられる。
3. 取り込んだ Demo の `Resources/ArenaDemo/` を、ゲームの名前の Resources フォルダに写して書き換える。
4. `DemoSceneBuilder` を写し、`ResourcesFolder` をそのフォルダの名前に、`MenuPath` と `ScenePathArgument` をゲームのものに、`PartsSlot` と `ProgressSlot` をゲームのセーブの名前に替えて、シーンを組み直す。

## 確かめる

- `dotnet test dotnet/Arena.Core.Tests`
- Unity の Test Runner の EditMode で `Arena.Core.Tests`・`Arena.Tests`
