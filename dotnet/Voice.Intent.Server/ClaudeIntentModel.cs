using System;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using JsonNode = System.Text.Json.Nodes.JsonNode;

namespace Voice.Intent.Server
{
    // Claude API の Messages に、要求をそのまま user の文として送り、構造化した出力 (JSON Schema) で命令と枠を受け取る。
    internal sealed class ClaudeIntentModel : IIntentModel, IDisposable
    {
        public const string MessagesPath = "v1/messages";

        // LLM が断ったときは、命令を選べなかったときと同じ答えにする。
        public const string NoIntentJson = "{\"intent\": null}";

        private static readonly UTF8Encoding _encoding = new UTF8Encoding(false);

        private readonly VoiceIntentOptions _options;
        private readonly string _apiKey;
        private readonly HttpClient _client;
        private readonly Uri _messages;

        public ClaudeIntentModel(VoiceIntentOptions options, string apiKey, HttpMessageHandler handler = null)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new ArgumentException(VoiceIntentOptions.ApiKeyVariable + " must not be empty", nameof(apiKey));
            }

            _apiKey = apiKey.Trim();
            _messages = new Uri(options.ApiBase, MessagesPath);

            // テストから渡す送り口は呼んだ側が持つので、ここでは閉じない
            _client = handler == null ? new HttpClient() : new HttpClient(handler, false);

            // 時間切れは 1 回ごとに設定の秒で決めるので、HttpClient の既定 (100 秒) では切らせない
            _client.Timeout = Timeout.InfiniteTimeSpan;
        }

        public string Name => _options.Model;

        public JsonObject BuildBody(VoiceLlmRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            // ゲームが送った本文ではなく読み直した要求を書き直して渡し、検証で落とした項目を LLM に見せない。
            var said = VoiceLlmJson.WriteRequest(request.Text, request.Grammar, request.Candidates);
            return new JsonObject
            {
                ["model"] = _options.Model,
                ["max_tokens"] = _options.MaxTokens,
                ["system"] = _options.SystemPrompt,
                ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = said }),
                ["output_config"] = new JsonObject
                {
                    ["format"] = new JsonObject { ["type"] = "json_schema", ["schema"] = IntentSchema.Build(request) },
                },
            };
        }

        public async Task<IntentModelAnswer> ChooseAsync(VoiceLlmRequest request, CancellationToken cancellationToken)
        {
            var body = BuildBody(request).ToJsonString();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_options.TimeoutSeconds));
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            try
            {
                using var content = new StringContent(body, _encoding, "application/json");
                using var message = new HttpRequestMessage(HttpMethod.Post, _messages) { Content = content };
                message.Headers.Add("x-api-key", _apiKey);
                message.Headers.Add("anthropic-version", _options.ApiVersion);
                using var response = await _client.SendAsync(message, linked.Token).ConfigureAwait(false);
                var answer = await response.Content.ReadAsStringAsync(linked.Token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    return IntentModelAnswer.Failed(
                        "Claude API HTTP " + ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture) + ErrorOf(answer));
                }

                return ReadMessage(answer, _options.MaxTokens);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
#pragma warning disable CA1031 // 待ちきれなかったときは送り口がどの例外で抜けても、時間切れとしてゲームに返すため
            catch (Exception) when (timeout.IsCancellationRequested)
#pragma warning restore CA1031
            {
                return IntentModelAnswer.TimedOut(
                    "Claude API gave no answer within " + _options.TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + "s");
            }
            catch (HttpRequestException e)
            {
                return IntentModelAnswer.Failed("Claude API is unreachable: " + e.Message);
            }
        }

        public void Dispose()
        {
            _client.Dispose();
        }

        // Messages の応答から、構造化した出力の文を取り出す。
        public static IntentModelAnswer ReadMessage(string answer, int maxTokens)
        {
            JsonNode root;
            try
            {
                root = JsonNode.Parse(answer ?? string.Empty);
            }
            catch (JsonException e)
            {
                return IntentModelAnswer.Failed("Claude API answered with invalid JSON: " + e.Message);
            }

            if (!(root is JsonObject message))
            {
                return IntentModelAnswer.Failed("Claude API answered with something other than a message");
            }

            var usage = Usage(message);
            var stopReason = Text(message["stop_reason"]);
            if (string.Equals(stopReason, "refusal", StringComparison.Ordinal))
            {
                return IntentModelAnswer.Answered(NoIntentJson, "refused by the model " + usage);
            }

            if (string.Equals(stopReason, "max_tokens", StringComparison.Ordinal))
            {
                return IntentModelAnswer.Failed(
                    "Claude API stopped at max_tokens " + maxTokens.ToString(CultureInfo.InvariantCulture) + " before finishing the answer");
            }

            if (message["content"] is JsonArray blocks)
            {
                foreach (var block in blocks)
                {
                    if (block is JsonObject part && string.Equals(Text(part["type"]), "text", StringComparison.Ordinal))
                    {
                        var text = Text(part["text"]);
                        if (text != null)
                        {
                            return IntentModelAnswer.Answered(text, usage);
                        }
                    }
                }
            }

            return IntentModelAnswer.Failed("Claude API answered without a text block (stop_reason " + (stopReason ?? "none") + ")");
        }

        private static string Usage(JsonObject message)
        {
            if (!(message["usage"] is JsonObject usage))
            {
                return string.Empty;
            }

            return "tokens in=" + Number(usage["input_tokens"]) + " out=" + Number(usage["output_tokens"]);
        }

        private static string ErrorOf(string answer)
        {
            try
            {
                if (JsonNode.Parse(answer ?? string.Empty) is JsonObject root && root["error"] is JsonObject error)
                {
                    return ": " + (Text(error["type"]) ?? "error") + ": " + (Text(error["message"]) ?? string.Empty);
                }
            }
            catch (JsonException)
            {
                // 前に立つプロキシが HTML などを返したときは、番号だけで知らせる。
            }

            return string.Empty;
        }

        private static string Text(JsonNode node)
        {
            return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
        }

        private static string Number(JsonNode node)
        {
            return node is JsonValue value && value.TryGetValue<long>(out var number) ? number.ToString(CultureInfo.InvariantCulture) : "?";
        }
    }
}
