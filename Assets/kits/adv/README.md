# Adventure Kit (`com.omnistove.game-kit.adv`)

アドベンチャーのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.adv": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/adv#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Adv > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Adv.Editor.SceneBuilder.Build` で組み、保存先を `-advScenePath Assets/....unity` で替えられる。
2. Play するとタイトルの一覧が出る。↑ ↓ で選び、Enter で決める。初めては「はじめから」だけが出る。
3. 台詞: Enter・Space・クリックで送る。文字を出している途中なら全文を出す。A でオート、Ctrl で読んだ台詞のスキップ、L でバックログを開け閉めし、バックログは ↑ ↓ で読み返す。選択肢は ↑ ↓ で選び、Enter で決める。
4. 調査: ← → か ↑ ↓ で調べる所を指し、Enter で調べる。調べた所には印が付く。Tab で移動・話を聞く・証拠品の一覧を開き、E で証拠品の一覧を開く。証拠品がそろうと次へ進む。
5. 対決: ← → で証言の文を前後に送り、X で揺さぶる。E で証拠品の一覧を開き、Enter でその証拠品を突き付ける。間違えると右上のゲージが減り、尽きたら Enter で証言の最初からやり直す。
6. 推理: ↑ ↓ で空欄を選び、Enter で候補の一覧を開いて埋める。空欄の下の行で Enter を押すと答えを出す。
7. 結末の台詞を読み終えるとタイトルに戻る。

一覧は Esc で 1 つ前に戻る。

### セーブして続きから遊ぶ

1. 遊んでいる途中で M を押し、「セーブする」を選んでスロットを選ぶ。調べた・揺さぶったときの台詞を流している間は「セーブする」が出ないので、読み終えてから押す。
2. Play し直すと、タイトルに「続きから」と「ロードする」が出る。「続きから」で最も新しいセーブから、「ロードする」で選んだスロットから続ける。セーブの前に読んだ台詞は Ctrl で飛ばせる。
3. 遊んでいる途中で別のセーブに戻るときは、M の一覧の「ロードする」を選ぶ。「タイトルへ戻る」でタイトルに戻る。

## 差し替える

1. `Resources/Adv/` の JSON を書き換える。
2. 見た目と音は、ブートストラップの欄に入れる。
3. 事件を別のものに替えたら、`Resources/Adv/save-slots.json` の `slotPrefix` も替える。

### サンプルを手本にする

キットが Packages の下に入っていて `Resources/Adv/` を書き換えられないときは、Demo サンプルと同じようにゲームの側に JSON を置く。

1. Package Manager でこのキットの Samples から Demo を Import する。
2. `Tools > Game Kit > Adv > Build Demo Sample Scene` でシーンを組んで Play し、タイトルと事件がキットのものと違うことを見る。
   コマンドラインからは `-batchmode -quit -executeMethod Adv.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-advDemoScenePath Assets/....unity` で替えられる。
3. サンプルの `Resources/AdvDemo/` をゲームの `Resources/` の下の別の名前のフォルダに写して書き換える。`Adv` という名前にはしない。
4. サンプルの `Scripts/Editor/DemoSceneBuilder.cs` を写し、`ResourcesFolder` を 3 のフォルダ名に、メニューと保存先をゲームのものに替える。
5. 4 のメニューでシーンを組み直す。

## 調査・対決・結末の段階を使う

`Bootstrap` に遊ばせるなら、章に `"type": "investigation"`・`"confrontation"`・`"ending"` の段階を書くだけでよい。

自分で事件を読んで `Bootstrap.Begin` に渡すときは、`Bootstrap` と同じ段階の種類を渡す。

```csharp
var content = CaseContentJson.Read(readText, stageTypes: Bootstrap.StageTypes);
```

## 調査と対決の画面を替える

1. `InvestigationView`・`ConfrontationView`・`MenuView` を継いだ部品を Prefab にし、`Bootstrap` の同じ名前の欄に入れる。空の欄はキットの仮の部品が描く。
2. 一覧の見出しや推理の「答えを出す」の文は、`Bootstrap` の Keys の欄のキーで引く。ゲームの文の表にそのキーを足し、`Bootstrap.Use(TextLookup)` で表を渡す。

## 確かめる

- `dotnet test dotnet/Adv.Core.Tests`
- Unity の Test Runner の EditMode で `Adv.Core.Tests`・`Adv.Tests`
- Demo サンプルを Import したら `Adv.Samples.Demo.Tests`
