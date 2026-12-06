# 声の命令の中継サーバー

`dotnet/Voice.Intent.Server` は、声の文法で決まらなかった言い方をゲームから受け、Claude API で命令に変えて返す。API キーはこのサーバーだけが持ち、ゲームには置かない。

## 起動する

1. Claude API のキーを環境変数に入れる。

   ```sh
   export ANTHROPIC_API_KEY=sk-ant-...
   ```

2. 使うモデルと Claude API を待つ秒を、`appsettings.json` の `VoiceIntent` の `Model` と `TimeoutSeconds` で決める。`TimeoutSeconds` はゲームの `timeoutSeconds` より短くする。

3. リポジトリの根で起動する。`http://127.0.0.1:8790` で待つ。

   ```sh
   make voice-intent-server
   ```

   キーが無いか設定が誤っていると、`[VoiceIntent]` の行に理由を出して終了コード 3 で止まる。

## ゲームからつなぐ

1. ゲームの `Resources/Tuning/voice-llm.json` に送り先を書く。

   ```json
   { "enabled": true, "endpoint": "http://127.0.0.1:8790/voice/intent", "timeoutSeconds": 6 }
   ```

2. Play して、文法に無い言い方をする。`[Voice]` のログに LLM が選んだ命令が出る。サーバーを止めていると、断った理由 (`LlmFailed`・`LlmTimeout`) が出る。

## 公開する

- 待つ口は `Urls` で替える (例: `Urls=http://0.0.0.0:8790`)。設定は `VoiceIntent__Model` のように環境変数でも上書きできる。
- 外に出すときは、TLS を受ける前段を置き、ゲームの `endpoint` を `https://` にする。
- 送り元の IP ごとの 1 分の上限を `RequestsPerMinute` で決める。
- 前段に `X-Forwarded-For` を付けさせ、中継の環境変数に `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` を入れる。中継は前段からしか届かない場所に置く。
- 生きているかは `GET /healthz` で見る。Claude API は呼ばない。
