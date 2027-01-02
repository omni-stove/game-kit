# Rhythm Kit (`com.omnistove.game-kit.rhythm`)

曲に合わせて流れてくるノーツを叩くリズムゲームのキット。

## 導入

1. Game Kit の README の「導入」の 1. と 2. に従い、`com.omnistove.game-kit` を `Packages/manifest.json` の `dependencies` に先に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.rhythm": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rhythm#v0.1.0"
   ```

3. `Tools > Game Kit > Rhythm > Build Scene` を選ぶ。`Assets/Rhythm/Scenes/Rhythm.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Rhythm.Editor.SceneBuilder.Build -rhythmScenePath Assets/Rhythm/Scenes/Rhythm.unity` で作る。遊べない譜面があれば、組むときに Console に `[Rhythm]` のエラーの行で出る。
4. 作ったシーンを開いて Play する。

## 遊ぶ

1. Play すると曲を選ぶ所から始まる。`D` で前の曲、`K` で次の曲を選び、`F` か `J` で決める。
2. 初めて遊ぶときは、決めた後にクリック音が 16 回鳴る。音に合わせてどれかのレーンのキーを叩く。測った音の遅れは保存され、次からは測らずに曲が始まる。
3. 4 本のレーンを上からノーツが降りてくる。判定線に重なったときに、左のレーンから順に `D`・`F`・`J`・`K` を叩く。帯の付いたノーツは帯の終わりまで押し続ける。
4. 曲が終わると結果になる。どれかのレーンのキーを叩くと曲を選ぶ所に戻る。
5. `Esc` かゲームパッドの `Start` で一時停止し、音量と操作の設定の画面が開く。もう一度押すと閉じ、止めた所の少し前から曲が鳴り直す。止めていた間のノーツは外れにならない。音の遅れを測っている間は開かない。
6. タッチ画面の機器では、画面の下にレーンのボタン、右上に一時停止のボタンが出る。

## 曲と遊び方を差し替える

キットの JSON は `Resources/Rhythm` にある。キットのファイルは書き換えず、ゲームの `Resources` の下の別のフォルダ (例えば `Resources/MyRhythm`) に同じ名前で置く。

1. 遊びの値は `tuning.json`、曲の一覧は `songs.json`、レーンと一時停止 (`Pause`) のキーは `input.json`、効果音の音量と間引きは `sounds.json`、曲を終えたときの振動は `feedback.json`、タッチ画面のボタンの並べ方は `touch-controls.json` に書く。置かなかったファイルはキットのものを読む。一時停止を閉じたときに何秒前から鳴らし直すかは `tuning.json` の `resumeRewindSeconds` で変える。
2. 譜面は、`songs.json` の `chartId` をファイル名にして、1. のフォルダの下の `Charts` に置く (例えば `Charts/chart.demo.json`)。
3. シーンのブートストラップ (`Rhythm` の GameObject) の Inspector で、`Tuning`・`Songs`・`Input Actions`・`Sound Data`・`Feedback`・`Touch Controls` に 1. の JSON を入れ、`Charts` に 2. の譜面を `chartId` を Id にして足す。`Charts` に無い譜面は、キットの `Resources/Rhythm/Charts` から読む。
4. ノーツ・レーン・判定線・長押しの帯の見た目は、ブートストラップの `Look` にプレハブを入れて替える。空の欄は四角で描く。
5. 同じ形の差し替えは `Assets/Samples` の Rhythm Kit の Demo にある。Package Manager で取り込み、`Tools > Game Kit > Rhythm Demo > Build Scene` を選ぶと、Demo の JSON と譜面を入れたシーンができる。
6. 音量と操作の設定は、`Rhythm` を頭にしたキーで保存する。別のゲームと分けるときは、ブートストラップの `Settings Key Prefix` を替える。

## 音を付ける

クリップが 1 つも無くても遊べる。無い効果音は鳴らさず、無い曲は譜面のテンポに合わせたクリック音で鳴る。

1. Project で `Create > GameKit > Sound Catalog` を選び、カタログを作る。
2. カタログの `Clips` に、次の Id でクリップを足す。
   - レーンを叩いた音は `hit`、外れの音は `miss`。
   - 判定の段ごとの音は `judge.` に `tuning.json` の `judges` の `id` を付けた Id (キットの値なら `judge.perfect`・`judge.great`・`judge.good`)。
   - 曲を終えたときの音は、クリアが `won`、失敗が `lost`。
   - 曲の音は `songs.json` の `audioId` (キットの曲なら `song.demo`)。
   - 音の遅れを測るときのクリックは `calibration`。`tuning.json` の `calibrationBpm` の速さで `calibrationBeats` 個のクリックを頭から並べた音にする。
3. ブートストラップの `Sound Catalog` にカタログを入れる。
4. 音量や、続けて鳴ったときの間引きを変えるときは、`sounds.json` の同じキーの行を書き換える。新しい段を足したときは、その段のキーの行も足す。
5. 曲を選ぶ間の BGM は、`Create > GameKit > Music Catalog` で作ったカタログの `Menu` に入れ、ブートストラップの `Music Catalog` に入れる。空なら無音のまま選ぶ。

## 前の版の `Sounds` の欄からカタログへ移す

前の版のブートストラップの `Sounds` の欄は無くなり、シーンを開き直すと中身は読まれない。シーンを組み直す前に、入れていたクリップを控えておく。

1. 「音を付ける」の 1. でカタログを作る。
2. `Sounds` の `Hit` に入れていたクリップを `hit`、`Miss` を `miss`、`Calibration` を `calibration` の Id で足す。
3. `Judges` の行は、行の Id の頭に `judge.` を付けた Id で足す (`perfect` なら `judge.perfect`)。
4. `Songs` の行は、行の Id (`audioId`) のまま足す。
5. 「音を付ける」の 3. のとおりブートストラップの `Sound Catalog` に入れる。
6. ゲームの `input.json` を置いているときは、キットの `Resources/Rhythm/input.json` に倣って `Pause` の操作を足す。足さなくても遊べるが、一時停止は設定の画面の既定のキーでしか開かない。

## 音の遅れを測り直す

1. Play を止め、`Application.persistentDataPath` の下の `saves/latency.json` を消す。
2. もう一度 Play して曲を決めると、クリック音が鳴って測り直す。

## Console の `[Rhythm]` の行で判定を確かめる

1. 音の遅れを測り終えると `[Rhythm] latency offset set to 31.3ms from 16 of 16 taps (0 discarded)` の行が出る。`latency offset kept` の行なら、音に合った叩きが足りずに前の値のままにしたので、「音の遅れを測り直す」でもう一度測る。
2. 曲が始まると `[Rhythm] started song 'demo' chart 'chart.demo' notes 62 latency offset +31.3ms` の行が出る。代わりに `has no chart` か `could not be read` の行が出たら、その行に出た場所に譜面を置くか、行に出た項目を直してから Play し直す。
3. 叩くたびに `[Rhythm] perfect press note 'a01' lane 0 offset -12.5ms combo 1` の行が出る。頭は `tuning.json` の `judges` の `id` (外れは `miss`)、`press` は叩き・`release` は長押しの離し、`offset` は負なら早く正なら遅い。どの判定も同じ向きにずれるなら、「音の遅れを測り直す」で測り直す。
4. 曲が終わると `[Rhythm] ended won score 65000 max combo 65 misses 0` の行が出る。`won` ならクリア、`lost` なら失敗。クリアに要るゲージは `tuning.json` の `clearGauge` で変える。
5. 演奏中に一時停止すると `[Rhythm] paused song 'demo' at 12.345s`、閉じると `[Rhythm] resumed song 'demo' paused at 12.345s from 10.345s` の行が出る。`from` が止めた位置より前に戻らないときは、`tuning.json` の `resumeRewindSeconds` を確かめる。
