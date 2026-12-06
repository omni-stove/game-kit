# 導入ガイド

キットを新しいゲームに入れ、武器・ルール・マップ・見た目を差し替えて、オフラインとオンラインで動かすまでの手順。

- `make <task>` と `mise run <task>` は Unity を batch mode で動かすので、Editor を閉じてから打つ。同じことをする Editor のメニューも併せて書く。
- `make` は `-` で始まる引数を食べ、空白を含むパスも分けてしまうので、そういう引数は `mise run <task> ...` で渡す。

## 1. 入れる

1. `Packages/manifest.json` の `dependencies` に足し、`Packages/packages-lock.json` もコミットする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
   "com.omnistove.game-kit.shooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shooter#v0.2.0"
   ```

   2 つのタグは同じ版にする (Shooter Kit の `package.json` が求める Game Kit の版)。

2. **Edit > Project Settings > Player > Active Input Handling** を `Input System Package (New)` か `Both` にする。
3. **Window > Package Manager** で Shooter Kit の **Samples** から **Demo Game** を **Import** する。
   取り込み先は `Assets/Samples/Shooter Kit/<版>/Demo Game/` (以下 `<Demo>`。このリポジトリでは `Assets/Samples/ShooterKitDemo/` で、中身は `Assets/kits/shooter/Samples~/Demo`)。
4. **Shooter > Build All Scenes** を一度実行する (`make build-scenes` でもよい)。
5. `<Demo>/Scenes/Bootstrap.unity` (射撃場) を開いて Play する。左クリックで撃ち、`2` と `1` で武器を持ち替えられれば入っている。

Editor のスクリプトが作るアセットとシーンの置き場 (出力先) は、Demo を入れていれば `<Demo>`、無ければ `Assets/kits/shooter`。各タスクの `--root <dir>` (`-shooterKitRoot`) で替えられる。

## 2. Demo の武器を 1 つ差し替える

射撃場のプレイヤーが持つ 2 つの武器は、`<Demo>/Weapons/ReferenceJson/Carbine556.json` と `<Demo>/Weapons/ReferenceJson/CompactPistol.json` から作られる。ここではピストルを差し替える。

1. `<Demo>/Weapons/ReferenceJson/CompactPistol.json` を開き、`id` は変えずに値を書き換える。例えば連射にして弾倉と威力を増やす。

   ```json
   "trigger": { "fireMode": "Auto", "fireInterval": 0.08 },
   "ammo": { "kind": "Magazine", "magazineSize": 40, "reserveAmmo": 120, "reloadSeconds": 2.27,
             "activeReloadWindowStart": 0.5, "activeReloadWindowLength": 0.15, "activeReloadFailSeconds": 0.6,
             "reloadStyle": "Whole", "reloadSecondsPerRound": 0 },
   "impact": { "damage": 45, "falloff": { "startDistance": 0, "endDistance": 50, "minMultiplier": 0.53 }, "structureRadius": 0 },
   ```

2. **Shooter > Build Weapon Assets** を実行する。Editor を閉じているなら次でもよい。

   ```sh
   mise run import-weapons "<Demo>/Weapons/ReferenceJson/CompactPistol.json" --out "<Demo>/Weapons/Reference"
   ```

   `<Demo>/Weapons/Reference/CompactPistol.asset` が GUID を保ったまま書き換わるので、シーンは作り直さなくてよい。
   JSON のどこかが不正なら何も保存せず、ファイルと項目の名前を Console (batch mode では終了コード 1) に出す。
3. `Bootstrap.unity` を Play し、`2` でピストルに持ち替えて左クリックを押し続ける。止めずに撃ち続け、弾倉が 40 発になっていれば差し替わっている。

武器の決まり:

- `id` は作った後に変えない。サーバーとクライアント、見た目のカタログは武器を `id` で突き合わせ、取り込みも `id` の変わる上書きを断る。別の武器にするなら、新しい UUID の `id` と新しいファイル名で足す。
- 名前は `nameKey` にキーを書き、文は `<Demo>/Resources/Localization/en/items.json` と `ja/items.json` の両方に同じキーで足す。
- 項目は `<Demo>/Weapons/Json/` の例を写して書く。

### 自分のゲームの武器

1. `Assets/MyGame/Weapons/Json/` に武器ごとの JSON を置く (ファイル名がアセット名になる)。
2. 一覧のアセットを **Assets > Create > Shooter > Weapon Catalog** で `Assets/MyGame/Weapons/WeaponCatalog.asset` に作る。
3. 取り込む。**Shooter > Import Weapons From JSON** でフォルダを選ぶか、次を打つ。`--catalog` を付けると、取り込んだ武器を `id` で一覧に足す。

   ```sh
   mise run import-weapons Assets/MyGame/Weapons/Json --out Assets/MyGame/Weapons --catalog Assets/MyGame/Weapons/WeaponCatalog.asset
   ```

4. 最初に持つ武器は **Assets > Create > Shooter > Loadout Definition** で作ったロードアウトのスロットに入れる。
5. 一覧とロードアウトを入口の `GameContent` (次の節) の **Weapon Catalog** と **Loadout** に入れる。

## 3. 入口 `GameContent` を作る

キットは、シーンに配線されていない中身を入口のアセット `GameContent` から引く。

1. **Shooter > Create Game Content** を実行する (`make game-content`、置き場を決めるなら `mise run game-content --path Assets/MyGame/Resources/ShooterKit/GameContent.asset`)。
   プロジェクトに候補が 1 つしか無い欄は埋まり、複数ある欄は空のまま Console に候補が出るので Inspector で選ぶ。
2. `GameContent` は `Resources/ShooterKit/` のどこかに 1 つだけ置く。2 つあると名前順で先のものを使い、エラーを出す。
3. **Shooter > Audit Replacements** (`make audit-replacements`) で、武器の `id` ごとの見た目の抜け・言語ごとの文言の抜け・空の必須の参照を点検する。

4. 調整値を変えるなら、キットの `Resources/Tuning/` から同じ名前の JSON を自分のフォルダに写して書き換え、`GameContent` の同じ名前の欄 (`grenade.json` なら **Grenade Tuning**) に入れる。

Demo のシーンは `GameBootstrap` に武器とルールを直に配線しているので、Demo のシーンでは `GameContent` の欄より配線が勝つ。

### キャラを交代させる

1. キャラごとに **Assets > Create > Shooter > Loadout Definition** でロードアウトを作り、持たせる武器と能力を入れる。
2. **Assets > Create > Shooter > Character Definition** でキャラを作り、次を入れる。
   - **Id**: 編成と交代で引く名前。キャラごとに違う値にする。空のキャラは編成に入れられない (アセットの名前では代わりにならない)。
   - **Max Health** と、1 のロードアウトを **Loadout** に。
   - 動きを変えるなら **Motor Settings**。空ならシーンのプレイヤーの動きのまま。
   - 見た目は **Visual Prefab**。空なら仮の体を **Body Color** の色で描く。
3. `GameContent` の **Characters** にキャラを並べる。0 番目のキャラの武器・能力・動き・体力・見た目で始まる。空にすると交代は無く、**Loadout** の武器と能力で始まる。
4. 交代の待ち時間などを変えるなら、`maxMembers`・`swapCooldownSeconds`・`autoSwapOnDown` を書いた JSON を作り、`GameContent` の **Roster Tuning** に入れる。空ならキットの既定の値。
5. `GameBootstrap` のあるシーンを Play する。Console に `[Party] roster members=` と並べたキャラの Id が出る。
6. キーボードの 5〜8 で並びの 1〜4 人目へ、P で次のキャラへ替える。持つ武器と体の見た目が替わり、Console に `[Party] swapped from=<前の Id> to=<次の Id>` が出る。替えられないときは `[Party] swap refused` と理由が出る。

## 4. ルールを差し替える

- ルールは `GameRulesDefinition` (**Assets > Create > Shooter > Game Rules**) か JSON で書く。JSON は `<Demo>/Rules/Json/*.json` の例を写して書く。
- JSON は **Shooter > Import Game Rules From JSON** か次で取り込む。ファイル名がアセット名になり、既存のアセットは GUID を保って中身だけ替わる。

  ```sh
  mise run import-rules Assets/MyGame/Rules/Json --out Assets/MyGame/Rules
  ```

- `<Demo>/Rules/*.asset` は **Shooter > Build Game Rules Assets** がコードの値で作り直すので、自分のルールは自分のフォルダに取り込む。
- 取り込んだルールは `GameContent` の **Rules** か、シーンの `GameBootstrap` の **Rules** に入れる。
- モードごとの点数や時間は `*Definition` (多くは **Assets > Create > Shooter > Modes** の下) に書き、`GameContent` のモードの欄に入れる。

## 5. マップを差し替える

### オフライン

- シーンに `GameBootstrap` と `MatchRunner` を付けた GameObject を置く。自分の床があるなら `GameBootstrap` の **Create Floor** を切る。敵を歩かせるなら NavMesh を焼く。
- モードごとに置く部品 (拠点・旗の台・台車・縮むエリアなど) は、`<Demo>/Scripts/Editor/*SceneBuilder.cs` が組み立てるシーンを見本にする。
- シーンを **File > Build Profiles** の一覧に載せる。
- シーンの Id とパスの表 (`Resources/Tuning/scene-transition.json` と同じ形) を自分のフォルダに作り、`GameContent` の **Scene Transition Tuning** に入れる。パスは `Assets/` から書く。
- メニューから移るシーンの Id は `MenuSceneSettings` (`GameContent` の **Menu Scenes**、空なら `Resources/Menu/MenuSceneSettings`) に書く。

### オンライン

- サーバーが読むマップは、`NetSpawnPoint` (と、モードに要る拠点・旗の台・台車・箱・脱出地点・縮むエリア) を置いたシーン。
- サーバーのマップの名前 (`-map` に渡す名前) を Id にして、オフラインと同じシーンの表にマップのシーンを書く。クライアントはこの表でサーバーのマップを開く。
- 当たり判定と NavMesh は、書き出すシーンを並べて書き出す。並べなかったマップの `server-data/maps/` のファイルは消えるので、残すマップも並べる。

  ```sh
  mise run export-server-data -mapScenes "Assets/MyGame/Scenes/MyArena.unity,<Demo>/Scenes/NetArena01.unity"
  ```

  毎回並べないなら、Editor のスクリプトから `MapCollisionExporter.UseMapScenes` に一覧を渡す (Demo は `ServerDataMaps` で渡している)。
- 出現位置などの地点 (`server-data/maps/<map>.points.json`) を書き出す `ServerRulesExporter` は、Demo の `BuildSceneList.ServerScenes` のシーンだけを見る。自分のマップを足すときはその一覧に足す。

## 6. 見た目・音・画面を差し替える

- 見た目と音は `GameContent` の「見た目・音」の欄のカタログに、武器のものは武器の `id` ごとに入れる。
- プレイヤーと敵の体は `GameContent` の **Character Rig** (根に Animator)。
- 体の骨が既定のリグと違うなら、足を段や坂に着ける IK の設定を差し替える。
  1. **Assets > Create > GameKit > Foot Placement Settings** で足の設定を作り、腰と左右の脚の 3 本の骨を、リグの根からのパス (`Hips/LeftThigh/LeftShin/LeftFoot` の形) で書く。
  2. **Assets > Create > Shooter > Character Foot Placement Settings** で体の設定を作り、**Foot Placement** に 1 の設定を入れる。IK を当てたくない姿勢は、姿勢ごとの重みを 0 にする。
  3. 伏せでも足を地面に着けるなら、2 の設定の **Prone Weight** を 0 より大きくする (既定は 0 で、伏せでは当てない)。
  4. 2 の設定を `GameContent` の **Character Foot Placement** に入れる。
- 体が人型 (Humanoid) のリグなら、プレイヤーと敵に武器のモデルを両手で持たせられる。
  1. **Assets > Create > Shooter > Character Weapon Hold Settings** で設定を作り、**Attach To Characters** をオンにする。
  2. 1 の設定を `GameContent` の **Character Weapon Hold** に入れる。
  3. 武器のモデルの、左手を添える子に `WeaponSocket` を付け、**Socket Key** に `Socket_Support` を書く。
  4. 合わない武器は、1 の設定の **Categories** か **Weapons** に持ち方を足して合わせる。
  5. 腕の曲がりを変えるなら、**Assets > Create > GameKit > Human Arm Settings** で設定を作り、1 の設定の **Arms** に入れる。
  6. 歩きや走りで銃を揺らすなら、1 の設定の **Sway Position Share** と **Sway Rotation Share** を 0 より大きくする。
  7. リロードで左手を弾倉と腰へ運ぶ。武器のモデルの弾倉の子に `WeaponSocket` を付け、**Socket Key** に `Socket_Magazine` を書く。目印の無い武器は 1 の設定の **Default Magazine** の位置へ運ぶ。運ばないなら **Reload Left Hand** をオフにする。
  8. 壁際で見える銃を手前へ引くなら、1 の設定の **Wall Retract** をオンにし、**Wall Mask** に壁のレイヤーを入れる。
- 体が人型 (Humanoid) のリグなら、頭と胴を注視点へ向けられる。
  1. **Assets > Create > Shooter > Character Look Settings** で設定を作り、**Attach To Characters** をオンにする。
  2. 1 の設定を `GameContent` の **Character Look** に入れる。
  3. 会話や警戒の処理から、体の `CharacterLook` の `LookAt` に注視点を渡し、終わったら `Clear` を呼ぶ。
  4. 角度や速さを変えるなら、**Assets > Create > GameKit > Human Look Settings** で設定を作り、1 の設定の **Look** に入れる。
- 体が人型 (Humanoid) のリグなら、撃たれた向きへ胴と頭を傾けられる。
  1. **Assets > Create > Shooter > Character Hit Recoil Settings** で設定を作り、**Attach To Characters** をオンにする。
  2. 1 の設定を `GameContent` の **Character Hit Recoil** に入れる。
  3. 戻る速さを変えるなら、**Assets > Create > GameKit > Human Recoil Settings** で設定を作り、1 の設定の **Recoil** に入れる。
- 体が人型 (Humanoid) のリグなら、縁とはしごに手を合わせられる。
  1. **Assets > Create > Shooter > Character Hand Contact Settings** で設定を作り、**Attach To Characters** をオンにする。
  2. 1 の設定を `GameContent` の **Character Hand Contact** に入れる。
  3. はしごの `Ladder` の **Rung Spacing** に、見た目の横木の間隔を入れる。足も横木に載る。足を載せないなら、1 の設定の **Uses Ladder Feet** をオフにする。
  4. 乗り物と固定銃の `VehicleSeat` の **Right Hand Grip**・**Left Hand Grip** に握る点 (前が指、上が親指の側)、**Right Foot Rest**・**Left Foot Rest** に足の裏を置く点 (前がつま先、上が甲) の Transform を入れる。銃と一緒に手を動かすなら、銃の子に置く。
  5. 遮蔽で、武器で塞がっていない手を壁につくなら、1 の設定の **Uses Cover** をオンにする。
  6. 協力扉 (`GroupHoldInteractable`)・レバー (`InteractObjective`)・Interact で拾う物 (`Pickup`) へ空いている手を伸ばすなら、手を当てる子に `HandGripPoint` を付ける (前が指、上が親指の側)。握る手を決めるなら **Side** を選ぶ。伸ばしておく秒数は 1 の設定の **Interact Touch Seconds**、伸ばさないなら **Reaches Interactables** をオフにする。
  7. ほかの物に手を合わせるなら、`ICharacterHandSource` を実装して体の `CharacterHandContact` の `AddSource` に渡す。足は `ICharacterFootSource` を実装して `AddFootSource` に渡す。
- 差し替える銃のモデル (一人称・敵の銃・付ける物) は、銃口・薬莢の出口・照準の点にする子に `WeaponSocket` を付け、**Socket Key** に `Socket_Muzzle`・`Socket_ShellEject`・`Socket_Sight` を書く。付ける物を載せる口は `Socket_<枠>`。子の名前では探さないので、目印の無い子は使われない。
- タレットを 1 つの Prefab で差し替えるなら、敵の方へ回す子に `TurretHead` を付ける。付いていなければ全体が回る。
- 画面 (HUD・メニュー) はキットに無い。Demo の `Shooter.Runtime.UI` を写して直すか、`GameSignals` と `CombatEvents` を読む自分の画面を作る ([Assets/kits/shooter/README.md](../Assets/kits/shooter/README.md) の「ゲームの中身をつなぐ」)。
- 文言は `<Demo>/Resources/Localization/<言語>/*.json` に、どの言語にも同じキーで書く。別の訳の仕組みを使うなら、`ITextSource` を実装して `GameText.Use` に渡す。

## 7. オフラインで動かす

1. 自分のシーン (か Demo の `<Demo>/Scenes/MainMenu.unity`) を開いて Play する。
2. 書き出したクライアントで試すなら `make build` (Windows は `make build windows`)。載るシーンは Build Profiles の一覧。

## 8. オンラインで動かす

オンラインは専用サーバーにだけつなぐ。サーバーは Unity のアセットを読めないので、変えたら書き出し直してからサーバーを起動し直す。

1. ネット対戦の設定は `NetMatchDefinition` (`<Demo>/Rules/NetMatch.asset`) に書く。ロードアウトと武器の一覧は、`GameContent` にあればそちらが使われる。
2. Editor を閉じて書き出し、コミットする。武器・ルール・調整値を変えたら 2 つ目をやり直す。

   ```sh
   make export-server-data     # マップ → server-data/maps/  (メニューは Shooter > Net > Export Server Data)
   make export-server-rules    # ルール・地点・調整値 → server-data/rules/ ほか (メニューは Shooter > Server Data > Export Rules And Points)
   ```

3. `make server-dotnet` でサーバーを手元に立てる (0.0.0.0:7777)。
4. Editor で `<Demo>/Scenes/MainMenu.unity` を開いて Play し、「ONLINE - QUICK MATCH」を押す。EOS が無ければ `127.0.0.1:7777` につなぐ。
   書き出したクライアントでは `-mode client -address <ホスト> -port 7777` を付けて起動すると、メニューを通らずにつなぐ。
5. Bot は人が 1 人もいないと置かれないので、試すときはクライアントを 1 人つなぐ。
