# Shooter Kit (`com.omnistove.game-kit.shooter`)

一人称・三人称のシューターのゲームの進行だけを持つ UPM パッケージ。画面・文言・見た目・音・武器やルールの中身は各ゲームが入れる。
新しいゲームに入れて差し替えるまでの手順は `docs/getting-started.md` にある。

## 導入

1. `Packages/manifest.json` の `dependencies` に、土台の Game Kit と一緒に足す。`#` の後ろは両方とも同じタグか SHA にし、`Packages/packages-lock.json` もコミットする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
   "com.omnistove.game-kit.shooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shooter#v0.2.0"
   ```

   0.1.0 から上げたときは、コンパイルエラーの出た所に Game Kit の名前空間の `using` を足す。

2. **Edit > Project Settings > Player > Active Input Handling** を `Input System Package (New)` か `Both` にする。
3. テストも回すなら、manifest に `"testables": ["com.omnistove.game-kit.shooter"]` を足す。
4. EOS を使うなら `com.playeveryware.eos` を入れる。

## ゲームの中身をつなぐ

1. `make game-content` (か **Shooter > Create Game Content**) で入口のアセット `GameContent` を作り、欄に自分のデータを入れる。
2. `make audit-replacements` で入れ忘れを点検する。
3. 画面は `GameSignals` の項目を購読して作る。項目は `GameSignal<T>` で、購読を始めたら `Value` を読んで合わせ、`Changed` で追う。値がまだ無いかは `HasValue` で見る。モードごとの状態は `ModeStatus.Detail` に届く。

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

4. 乗り物を足すなら、`IVehicleMotor` を実装した MonoBehaviour を `Vehicle`・`VehicleMotorLink` と同じ GameObject に付ける。
5. 自分のクラウドセーブやサインインを使うなら、`SubsystemRegistration` の初期化で `ICloudSaveBackend` を `CloudSaveBootstrap.Backend` に、`IAccountBackend` を `AccountBootstrap.Backend` に入れる。
6. 武器に属性を持たせ、敵に耐性を書くなら、次の順に書く。
   1. 属性の一覧を `Resources/Tuning/damage-types.json` に書き、`GameContent` の `Damage Types Tuning` に入れる。空ならキットの同じ名前のファイルが読まれる。`damageTypes` に属性の Id を並べ、`defaultDamageType` に属性を書いていない武器が当たるときの属性を書く。
   2. 武器の JSON の `round` に `"damageTypeId": "fire"` のように属性の Id を書き、**Shooter > Import Weapons From JSON** で武器のアセットに取り込む。書かない武器は `defaultDamageType` の属性で当たり、ダメージは今までと同じになる。
   3. 敵のデータ (`EnemyDefinition`) の `Resistances` に耐性を足す。データを使わない敵や的は、その `Damageable` の `Resistances` に足す。`Damage Type Id` に属性の Id を書き、`Kind` を `Multiplier` にすると `Value` を掛け (0.5 で半分、0 で効かない)、`Reduction` にすると `Value` を引く。耐性を書かない敵は今までと同じダメージを受ける。
   4. 耐性を書いた敵をその属性の武器で撃ち、出るダメージの数字が耐性の分だけ小さくなるのを見る。
7. 部位ごとにダメージの倍率を変えたり、壊せる部位を作ったりするなら、次の順に書く。
   1. 敵のデータ (`EnemyDefinition`) の `Parts` に部位を足す。データを使わない敵や的は、その `Damageable` の `Parts` に足す。`Id` に部位の名前を、`Multiplier` に当たったときに掛ける倍率を書く。壊せる部位は `Durability` に壊れるまでのダメージを、`Broken Multiplier` に壊れた後の倍率を書く (負なら `Multiplier` のまま)。
   2. 部位にする当たり判定の `Hitbox` の `Part Id` に、1 で書いた `Id` を書く。`Part Id` が空の当たり判定は今までと同じダメージを受ける。部位の倍率は `Zone` の倍率の後、耐性の前に掛かる。
   3. 壊したときに見た目を変えるなら、`Damageable` の `PartBroken` を受ける。体力が満たし直されると (リスポーンなど)、壊れた部位も直る。
   4. 部位を撃ち、Console に `[Combat] part broken` と部位の Id が出て、それからその部位に出るダメージの数字が `Broken Multiplier` の分だけ変わるのを見る。
8. プレイヤーにキャラを交代させるなら、次の順に入れる。
   1. **Assets > Create > Shooter > Character Definition** でキャラを作り、**Id** (キャラごとに違う値。空なら編成に入れられない)・**Max Health**・**Loadout** を入れる。動きを変えるなら **Motor Settings**、見た目は **Visual Prefab** (空なら仮の体を **Body Color** で描く) に入れる。
   2. `GameContent` の **Characters** にキャラを並べる。0 番目のキャラで始まる。空なら交代は無い。
   3. 交代の待ち時間などを変えるなら、`maxMembers`・`swapCooldownSeconds`・`autoSwapOnDown` を書いた JSON を **Roster Tuning** に入れる。
   4. `GameBootstrap` のあるシーンを Play し、キーボードの 5〜8 か P で替える。武器と見た目が替わり、Console に `[Party] swapped` の行が出るのを見る。
9. グラップルの縄を見せるなら、**Assets > Create > Game Kit > Rope Setting** で縄の設定を作り、グラップルの能力 (`GrappleAbilityDefinition`) の `Rope Setting` に入れる。縄は掛かっている間だけ手から刺さった点まで描かれ、離すと消える。手元の位置は `Hand Offset` (体からのローカルのオフセット) で合わせる。`Rope Setting` が空なら縄は描かれない。

## Demo サンプル

1. **Window > Package Manager** で Shooter Kit の **Samples** から **Demo Game** を **Import** する。
2. **Shooter > Build All Scenes** を一度実行する (Editor を閉じて `make build-scenes` でもよい)。キャンペーンのシーンだけを組み直すなら、`-batchmode -quit -executeMethod Shooter.Editor.CampaignSceneBuilder.Build` で組む。
3. キャンペーンを遊ぶ。チェックポイントを通るたびと、ミッションに書いたオートセーブの間隔ごとにセーブされる。戦闘中とカットの間はオートセーブを待ち、終わってから保存する。
4. ミッションを抜けてメインメニューに戻り、「続きから」を押す。最後のセーブの地点から始まり、開けた扉は開いたまま、拾った物は消えたまま、倒した敵は居ないままになる。セーブが壊れていても、前の世代のバックアップが読めれば、その時点から始まる。「最初から」を押すと、そのミッションのセーブとバックアップがすべて消える。
5. セーブして読み直す流れを通しで確かめるなら、Editor を閉じて `-batchmode -executeMethod Shooter.Editor.CampaignSmokeRun.Run` を打つ (Play Mode に入るので `-quit` は付けない)。終わると Console に `placed restored=` で戻せた配置物の数が出て、全部戻っていれば終了コード 0 で閉じる。
6. 耐性の違いを見るなら、`Scenes/TpsRange` を開いて Play し、壁で囲った中の Charger と、ほかの敵を同じ銃で撃つ。Charger に出るダメージの数字は、同じ部位に当てたときにほかの敵に出る数字の半分 (端数は四捨五入) になる。

このリポジトリでは `Assets/Samples/ShooterKitDemo` が `Samples~/Demo` へのシンボリックリンクなので、サンプルは `Samples~/Demo` の下を直す。
