# 専用サーバー

`dotnet/Shooter.Server` は Unity を使わない .NET のサーバーで、Unity で `server-data/` に書き出したマップ・ルール・調整値を読む。オンラインは専用サーバーにだけつなぐ。

## データを書き出す

シーン・ルール・調整値を変えたら、Editor を閉じて書き出し、コミットする。

```sh
make export-server-data     # マップ
make export-server-rules    # ルール・地点・調整値
```

書き出しや `scripts/lint.sh` が落ちたら、出たメッセージのとおりに直す。手で保つルールとサーバーだけの調整値は、`server-data/rules/hand-written.txt` と `scripts/server-tuning.txt` に足す。

## 動かす

```sh
make server-dotnet                                       # 手元で 0.0.0.0:7777
make eos-sdk ARGS="--fetch"                              # (任意) EOS を入れる
make server-image                                        # shooter-server:local
docker compose -f docker/server/compose.yaml up -d
```

- arm64 のイメージで EOS を使うときは、SDK の zip から置く ([dotnet/ThirdParty/EOSSDK](../dotnet/ThirdParty/EOSSDK/README.md))。
- EOS の認証情報はイメージに入れず `--env-file` で渡す (`eos.env` はコミットしない)。
- クライアントとサーバーは同じ版でビルドしたものを使う。
- 管理のコマンド (キック・BAN) は標準入力で打つ。docker では `stdin_open: true` にして `docker attach` で打つ。
- サーバーが書き出すファイル (BAN の一覧・持ち物庫・通報・テレメトリ) は、docker ではボリュームに置く。
- 止めるときの docker や Kubernetes の猶予は `-drain-timeout` より長くする。
- Bot は人が 1 人もいないと置かれないので、試すときはクライアントを 1 人つなぐ。

## CI のテンプレート

`templates/github-workflows/` のファイルを、ゲームのリポジトリの `.github/workflows/` に写す。

- `server-image.yml`: リポジトリの変数 `SERVER_IMAGE` に push 先を入れる。
- `map-data.yml`: Secrets に `UNITY_LICENSE` を入れる。失敗したら `make export-server-data` してコミットする。
