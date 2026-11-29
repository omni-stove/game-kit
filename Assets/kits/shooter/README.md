# Shooter Kit (`com.omnistove.game-kit.shooter`)

一人称・三人称のシューターのゲームの進行 (ルール・戦闘・移動・乗り物・ネット対戦) だけを持つ UPM パッケージ。
画面・文言・見た目・音・武器やルールの中身は持たない。各ゲームはキットの口に合わせて、それらを自分で実装する。
サンプル **Demo Game** (`Samples~/Demo`) は、その実装例の一つ。

項目・型・値は README に書かず、次の正本を見る。

| 知りたいこと | 正本 |
| --- | --- |
| Unity の版・依存パッケージ | `package.json` |
| コマンドと引数 | `mise tasks` (`.mise/tasks.toml`) |
| 武器・ルールのデータの項目 | `Shooter.Core` の Spec |
| 調整値の項目と既定値 | `Resources/Tuning/*.json` |
| アセット・コンポーネントの欄 | 各型の Inspector の Tooltip |
| UI へ出る状態 | `Scripts/Runtime/GameSignals.cs` のプロパティと、その型 |
| EOS の設定の名前 | `Scripts/Core/EosCredentials.cs` |
| 新しいゲームに入れて差し替える手順・データで変えられる場所 | `docs/getting-started.md` |
| 専用サーバー | `docs/dedicated-server.md` |

## 導入

1. `Packages/manifest.json` の `dependencies` に、土台の Game Kit (`Assets/kits/core`) と一緒に足す。`#` の後ろは両方とも同じタグか SHA にし、`Packages/packages-lock.json` もコミットする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
   "com.omnistove.game-kit.shooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shooter#v0.2.0"
   ```

   Shooter Kit 0.2.0 は Game Kit 0.2.0 を求める。0.1.0 から上げると、ジャンルに依らない型 (操作設定・文の表・状態異常・アビリティ・キャンペーンの進行・ネットの表など) は `Shooter.*` から Game Kit の `GameKit.Core`・`GameKit.World`・`GameKit.Net`・`GameKit.Runtime` へ移っている。名前は変わらないので、`using` を足して直す。

   このほかに、次のものも移っている。武器・モード・ネットに結びついた部分は shooter に残る。

   | 分野 | 移った先と型 | shooter に残るもの |
   | --- | --- | --- |
   | 揺れ・プール | `GameKit.Core`: `CameraShakeModel`・`CameraShakeSample`・`CameraShakeTrauma`・`PresentationPool` | `CameraShake`・`CameraShakeSettings` (武器の種類ごとの揺れ) |
   | BGM | `GameKit.Runtime`: `MusicCatalog`・`MusicPlayback` (曲の再生と切り替え) | `MusicPlayer` (`GameSignals.ModeStatus` から場面を選んで渡すだけ) |
   | ダメージの数字 | `GameKit.Core`: `DamageNumberSettings`・`DamageNumber`・`DamageNumberFeed`。`GameKit.Runtime`: `DamageNumberCatalog` | `DamageNumberHits` (当たった場所の判定) |
   | 天候 | `GameKit.Core`: `WeatherSpec`・`WeatherPreset`・`WeatherJson`・`WeatherLog`・`WeatherChoice`・`IWeatherRules`。`GameKit.Runtime`: `WeatherController` | `WeatherTuningSource`、NetV2 での同期 (`NetV2WeatherPart`) |
   | 字幕・チェックポイント | `GameKit.Runtime`: `SpeechFeed`・`SubtitleSpeech` (話した字幕)、`CheckpointTrigger` と保存の口 `ICheckpointSaver` | `SubtitleFeed` (`Say` は `SpeechFeed` へ渡す。`CuePlayed`・`SquadReplied` は残る)。`CampaignRunner` が `ICheckpointSaver` を満たす |

   Game Kit 0.2.0 には、どのジャンルでも使う次の機能も新しく入っている。どれも調整値を JSON で持ち、既定の置き場は `Resources/Tuning/` (各 `*Json.ResourcePath`)。使い方は Game Kit の `Minimal` サンプルがつないでいる。

   | 機能 | 型 |
   | --- | --- |
   | 音量の設定 (全体・効果音・BGM・ボイスとミュート) | `VolumeSettings`・`VolumeChannel` (`GameKit.Core`)、`VolumeSettingsStore`・`VolumeApplier` (`GameKit.Runtime`) |
   | 入力機器に合わせたボタン表示 | `ButtonGlyphSpec`・`ButtonGlyphJson` (`GameKit.Core`)、`ButtonGlyphResolver`・`LastUsedInputDevice`・`ButtonGlyphCatalog` (`GameKit.Runtime`) |
   | ステータス補正とクールダウン | `StatSheet`・`StatModifier`・`StatSheetJson`、`CooldownCharges`・`CooldownSpec`・`CooldownJson` (`GameKit.Core`) |
   | ヒットストップと陣営 | `HitStop`・`HitStopSpec`・`HitStopJson` (`TimeScaleArbitration` に乗る)、`FactionTable`・`FactionJson` (`GameKit.Core`) |
   | ロード画面とシーン切り替え | `SceneTransition`・`SceneTransitionSpec`・`SceneTransitionJson` (`GameKit.Core`)、`SceneTransitionRunner`・`SceneTransitionDriver`・`ILoadingScreen` (`GameKit.Runtime`) |

2. **Edit > Project Settings > Player > Active Input Handling** を `Input System Package (New)` か `Both` にする。
3. テストも回すなら、manifest に `"testables": ["com.omnistove.game-kit.shooter"]` を足す。

EOS (`Shooter.NetEos`) は `com.playeveryware.eos` を入れたときだけコンパイルされる。

## 各ゲームが実装するもの

| 実装するもの | キットの口 |
| --- | --- |
| 武器・ルール・調整値・見た目と音の参照 | 入口のアセット `GameContent` |
| 画面 (HUD・メニュー・ポーズ) と文言 | 状態は `GameSignals`、出来事は `CombatEvents` から読み、操作の口を `GameUi` に入れる |
| 乗り物の動き方と操作の当て方 | `IVehicleMotor`・`IVehicleControlScheme` |
| クラウドセーブの保存先・サインイン | `ICloudSaveBackend` (GameKit.Runtime)・`IAccountBackend` |

### データ

入口のアセット `GameContent` を `make game-content` (か **Shooter > Create Game Content**) で作り、欄に自分のデータを入れる。入れ忘れは `make audit-replacements` で点検する。

### 画面

`GameSignals` の項目は `GameSignal<T>` で、今の値 `Value`・値があるか `HasValue`・変わったときの `Changed` を持つ。購読を始めたら `Value` を読んで合わせる。モードごとの状態は `ModeStatus.Detail` に入る。

```csharp
private void OnEnable()
{
    GameSignals.HudModel.Changed += Bind;
    Bind(GameSignals.HudModel.Value);
}

private void OnDisable()
{
    GameSignals.HudModel.Changed -= Bind;
}
```

モードの状態は `GameSignals.ModeStatus` (GameKit.Core の `ModeStatus`) の `Detail` に届き、ネット対戦にあるモードもオフラインと同じ型で届く。`ModeSession` は GameKit.Core に、`ExtractionStatus` は `Shooter.Runtime` に、ほかの `Detail` の型は `Shooter.Core` にある。画面は `Detail` の型を見て何を出すかを決める (Demo は型ごとに書式役を登録して文字にしている)。

| モード | `Detail` の型 |
| --- | --- |
| チームデスマッチ | `ModeSession` |
| Free for All | `FreeForAllStanding` |
| Kill Confirmed | `KillConfirmed` |
| Hardpoint | `Hardpoint` |
| Domination | `DominationStatus` (拠点ごとの持ち主・占領の進み・取り合い) |
| Search and Destroy | `SearchAndDestroyStatus` |
| Capture the Flag | `CaptureTheFlagStatus` |
| Payload | `PayloadStatus` |
| Execution | `ExecutionStatus` |
| Guardian | `GuardianStatus` |
| Gun Game | `GunGameStatus` |
| Battle Royale | `BattleRoyaleStatus` (物資投下の印・復帰までの秒と残り回数も入る) |
| Horde | `HordeStatus` |
| Infected | `InfectedStatus` |
| Extraction | `ExtractionStatus` |
| VIP 護衛 | `VipStatus` (VIP の ID・脱出の進み・守る側・自分が VIP か) |

### 機能ごとの口

調整値の項目と既定値は `Resources/Tuning/*.json`、欄の意味は各型の Tooltip を見る。入口の `GameContent` に JSON を入れればそちらを読む。

#### 操作設定

- どのジャンルでも使う値 (感度・視野角・音量・字幕・色覚・振動・ジャイロなど) は GameKit.Core の `ControlSettings`、シューターの値 (ADS の感度・武器の揺れ・血・エイムアシスト・ジャイロを照準中だけ効かせるか・ダッシュ/しゃがみ/ADS の押し方) は `ShooterControlSettings` が持つ。
  シューターの値は `settings.Shooter()` で読み、`settings.WithShooter(s => s.WithAimAssist(false))` で変える。
- アクセシビリティの値 (字幕の大きさと背景の濃さ・文字の拡大・動きを減らす・操作ごとの押し方) は GameKit.Core の `AccessibilitySettings` (`settings.Accessibility`) が持ち、`settings.WithAccessibility(...)` で変える。
  キットは動きを減らすを画面の揺れと武器の揺れに掛け (`ControlSettingsInstaller`)、傾きの押し方を `HoldActionKeys.Lean` のキーで引く (`LeanController`・`NetV2LocalPlayer`。無ければ部品に入れた押し方)。
  ダッシュ・しゃがみ・ADS の押し方は機器ごとに `ShooterControlSettings` が持つので、`AccessibilitySettings` には入れない。字幕と文字の大きさは画面が掛ける (Demo は `SubtitleView`・`DemoTextScale`)。
- 保存は GameKit.Runtime の `ControlSettingsStore` (鍵 `Shooter.ControlSettings`、版 16) で、シューターの値は `"game"` の下、アクセシビリティの値 (`ControlSettings.Accessibility`) は `"accessibility"` の下に入る。版 15 までの保存もそのまま読め、アクセシビリティの値は初期値になる。シューターの値まで読み書きするには `ControlSettingsInstaller.CreateStore()` で作る。

#### 文言

- キットのゲームの流れは文を持たず、キーと `LocalizedText` (GameKit.Core) だけを出す。どの言語で何を出すかは画面が決める。
- GameKit.Core の `StringTable`・`GameLanguage`・`ITextSource` は、使わなくてもよい既定の道具。Demo の画面は `ITextSource` から文を引き、既定では今の言語の `StringTable` を使う。別の訳の仕組みを使うなら、`ITextSource` を実装して渡す。

#### UI の拡大と色覚

- UI の拡大は操作設定の `ControlSettings.UiScale` (1 = 100%) にある。キットは画面を持たないので、ゲームが自分の `PanelSettings.scale` に掛け、`AppliedControlSettings.Changed` で掛け直す (Demo は `DemoPanelSettings`)。
- 色覚のパレットは `ControlSettings.Palette` で選び、色は `TeamColors.Current` (GameKit.Core の `TeamPalette`) から引く。味方・敵・中立・強調・目的・危険・競合・解除済みの色があり、
  見る側のチームは `GameSignals.PaletteViewer` に届く。色を見分けにくい人向けのパレットでは `UsesMarks` が立つので、`MarkOf` の印も添えて色だけに頼らない。
  キットが描く物 (爆弾・設置場所・縮むエリアの境界) はすでにパレットを通している。

#### Payload

- シーンに `PayloadRunner` と `PayloadCart` を置く。台車の道筋の点・中継点・範囲は `PayloadCart` に、攻め側と倒れてから戻るまでの秒は `PayloadRunner` に入れる。
  速さ・押す人数ごとの倍率・押されないときの戻り方・中継点で足す時間・持ち時間は `payload.json` から読む。`PayloadDefinition` のアセットを入れれば、これらをまとめてそちらから読む。
- 台車の見た目は `PayloadCart` に Collider 付きの物を入れる。空なら箱を作る。
- 専用サーバーで遊ぶには、`make export-server-rules` が台車の道筋をマップの地点ファイルに書き出す (`docs/dedicated-server.md`)。

#### Battle Royale の物資と復帰

- 物資投下は `BattleRoyaleRunner` の `SupplyDropper` が、縮むエリアの段階ごとに、次の円の中へ決めた数と間隔で箱を落とす。数・間隔・中身の表・開ける距離は `supply-drops.json` に、
  箱の見た目 (開ける前・開けた後) は `SupplyDropper` に入れる。空なら仮の箱を作る。
- 復帰は `redeploy.json` の段階 (`lastPhaseIndex`) までに倒された人を、残り回数 (`charges`) がある間、`delaySeconds` 後にパラシュートで戻す。
- 画面は `BattleRoyaleStatus` の物資投下の印と、自分の復帰までの秒・残り回数を出す。

#### 購入経済

- Search and Destroy のラウンドに人ごとの財布を付ける。額は `economy.json` の財布の欄に、買える品と値段は同じファイルの `items` に入れる (Horde のチームで分け合う通貨とは別物)。
- 画面は `GameSignals.Wallet` (GameKit.Core の `WalletStatus`: 所持金・上限・買える時間か) を出し、`GameSignals.BuySender` (`IBuySender.Buy`) で買い、
  答えは `CombatEvents.PurchaseAnswered` で受ける (断った理由も入る)。オフラインでもネット対戦でも同じ口で、ネット対戦では額をルールの JSON の `match.economy` から読む。

#### ミューテーターとプレイリスト

- ミューテーターはルールの一部を上に重ねたもの (`GameRulesJson.Parse(text, sourceName, baseRules)` と同じ書き方) で、`mutators.json` に Id ごとに置き、`GameRulesOverride.PushMutator` で積む。
- プレイリストはモード・マップ (シーン)・ルール名・ミューテーターの並びで、`playlists.json` に置く。オフラインでは `PlaylistRunner.Begin` で始め、試合が終わるたびに次のシーンへ進む。
  専用サーバーは同じ書き方のファイルを `-playlist` で読み、試合の合間にモードとルールを替える。

#### 暗視・サーマル

- 照準の `SightSpec.visionMode` (`Night`・`Thermal`) は覗いている間だけ効く。ゴーグルは `VisionGogglesDefinition` (アビリティ) で、アビリティのキーで掛け外しする。見え方を複数並べる (`Modes`) と、押すたびに 1 つ目で掛ける→次の見え方→…→外す、と進む。掛けるときだけ回数と待ち時間を使う。
  どちらも操作するプレイヤーの `VisionModeController` が決め、今の見え方を `GameSignals.Vision` (`VisionStatus`) に出す。
- 画面は `GameSignals.Vision` を見て覆いを描く。覆いの画像と色・入れ切りの音・サーマルで敵に貼る材質は `GameContent` の vision のカタログ (`VisionVisualCatalog`) から取り、
  空なら色だけで覆い、材質はコードで作る。ネット対戦では `NetV2VisionPart` が手元で同じように掛け外しし、サーバーは扱わない。

#### ドローン

- `DroneDeployDefinition` (置ける物のアビリティ) を持たせる。置くとその場から操縦を始め、近くの敵をミニマップと印に出す。置いている間にアビリティを短く押すと戻す。
- 操縦の状態 (操縦しているか・電池と離れられる距離の残り・見つけた敵の数) は `GameSignals.Drone` (`DroneStatus`) に出る。見た目は置ける物の見た目に入れ、空なら胴と羽の箱を作る。
- ネット対戦では専用サーバーが飛ばし (`server-data/tuning/deployables.json` に `Drone` の種類を置く)、`NetV2DronePart` が操縦の入力を送る。近くの敵に印を付けるのはオフラインだけ。

#### 盾

- 武器のデータの部品 `shield` (`RiotShieldSpec`、Inspector では `WeaponDefinition` の盾の欄) で、武器を盾にする。持っている間は前に盾を出して弾を止め、撃てなくなり、攻撃のボタンで盾で殴る。
- 盾の見た目と当たり判定は盾の欄の Prefab (根に Collider) に入れる。空なら幅と高さの板を作る。
- オフラインだけ。ネット対戦のルールの武器には入れない。

### 乗り物

`IVehicleMotor` を実装した MonoBehaviour を、`Vehicle`・`VehicleMotorLink` と同じ GameObject に付ける。操作の当て方を替えるなら、`IVehicleControlScheme` の実装も付ける。

### 保存先とサインイン

`ICloudSaveBackend` を `CloudSaveBootstrap.Backend` に、`IAccountBackend` を `AccountBootstrap.Backend` に、`SubsystemRegistration` の初期化で入れる。入れなければ EOS を使い、EOS も無ければ手元だけで動く。

クラウドへ同期するのは `CloudSaveBootstrap.RegisterSlots(owns, startupSlots, canRead)` で登録したスロットだけ。自分のセーブも同期するなら、`SubsystemRegistration` の初期化で、どのスロットが自分のものか・起動時に見に行くスロット・クラウドの中身を読めるか (読めなければ `false` か `FormatException`) を登録する (プロフィールは `ProgressionCloudSave`、マッチングのレートは `SkillCloudSave`、キャンペーンは `CampaignCloudSave` が登録する)。

マッチングのレートは進行のプロフィールではなく本体の `SkillRecorder` がスロット `skill` に持ち、`SkillBootstrap.Current.Rating` で読む。進行を外したゲームでもレートは回る。版 5 までのプロフィールにあったレートは、`skill` が無いときだけ `ProgressionRecorder` が読み込んだときに引き継ぐ。

装備などの解放は `Unlocks.IsUnlocked(id)` で問い合わせる。門 (`Unlocks.Install(gate)`) が無ければすべて解放で、進行 (`ProgressionBootstrap`) を入れるとプロフィールのレベルで決まる。別の決め方を使うなら自分の門を入れ、外すときは `Unlocks.Uninstall(gate)` に同じ門を渡す。

## Demo サンプル

1. **Window > Package Manager** で Shooter Kit の **Samples** から **Demo Game** を **Import** する。
2. **Shooter > Build All Scenes** を一度実行する（Editor を閉じて `make build-scenes` でもよい。`make setup` もアビリティのアセットを作った後にこれを実行し、続けてサーバーのルール・地点・調整値も書き出す）。全シーンを作り直し、ネット対戦のマップの当たりも書き出す。

このリポジトリでは `Assets/Samples/ShooterKitDemo` が `Assets/kits/shooter/Samples~/Demo` へのシンボリックリンクなので、サンプルは `Samples~/Demo` の下を直す。
