using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using GameKit.Core;
using Microsoft.AspNetCore.Http;
using JsonNode = System.Text.Json.Nodes.JsonNode;

namespace Voice.Intent.Server
{
    // ゲームの要求を読み、LLM に命令を選ばせ、ゲームと同じ VoiceLlmJson.ReadResponse で確かめた結果だけを返す。
    internal sealed class VoiceIntentEndpoint : IDisposable
    {
        public const string ContentType = "application/json";
        public const string ErrorItem = "error";

        // 不正な UTF-8 を置き換え文字で読み進めず、要求の誤りとして断る。
        private static readonly UTF8Encoding _strictUtf8 = new UTF8Encoding(false, true);

        private readonly IIntentModel _model;
        private readonly VoiceIntentOptions _options;
        private readonly TextWriter _log;
        private readonly PartitionedRateLimiter<string> _limiter;

        public VoiceIntentEndpoint(IIntentModel model, VoiceIntentOptions options, TextWriter log)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            if (options.RequestsPerMinute > 0)
            {
                _limiter = PartitionedRateLimiter.Create<string, string>(client => RateLimitPartition.GetFixedWindowLimiter(
                    client,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.RequestsPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));
            }
        }

        public async Task HandleAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var clock = Stopwatch.StartNew();
            var cancellationToken = context.RequestAborted;
            var client = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            if (_limiter != null)
            {
                using var lease = _limiter.AttemptAcquire(client);
                if (!lease.IsAcquired)
                {
                    await Reply(context, StatusCodes.Status429TooManyRequests, Error("more than " + _options.RequestsPerMinute.ToString(CultureInfo.InvariantCulture) + " requests a minute from " + client), clock, cancellationToken).ConfigureAwait(false);
                    return;
                }
            }

            if (!context.Request.HasJsonContentType())
            {
                await Reply(context, StatusCodes.Status415UnsupportedMediaType, Error("the request must be " + ContentType), clock, cancellationToken).ConfigureAwait(false);
                return;
            }

            string json;
            try
            {
                json = await ReadBody(context.Request, _options.MaxRequestBytes, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (BadHttpRequestException e)
            {
                await Reply(context, e.StatusCode, Error(e.Message), clock, cancellationToken).ConfigureAwait(false);
                return;
            }
            catch (DecoderFallbackException)
            {
                await Reply(context, StatusCodes.Status400BadRequest, Error("the request is not UTF-8"), clock, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (json == null)
            {
                await Reply(context, StatusCodes.Status413PayloadTooLarge, Error("the request is larger than " + _options.MaxRequestBytes.ToString(CultureInfo.InvariantCulture) + " bytes"), clock, cancellationToken).ConfigureAwait(false);
                return;
            }

            VoiceLlmRequest request;
            try
            {
                request = VoiceLlmJson.ReadRequest(json, "request from " + client);
            }
            catch (TuningJsonException e)
            {
                await Reply(context, StatusCodes.Status400BadRequest, Error(e.Message), clock, cancellationToken).ConfigureAwait(false);
                return;
            }

            IntentModelAnswer answer;
            try
            {
                answer = await _model.ChooseAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _log.WriteLine(VoiceIntentApp.LogTag + " the game closed the request after " + Milliseconds(clock));
                return;
            }

            switch (answer.Outcome)
            {
                case IntentModelOutcome.TimedOut:
                    await Reply(context, StatusCodes.Status504GatewayTimeout, Error(answer.Detail), clock, cancellationToken).ConfigureAwait(false);
                    return;
                case IntentModelOutcome.Failed:
                    await Reply(context, StatusCodes.Status502BadGateway, Error(answer.Detail), clock, cancellationToken).ConfigureAwait(false);
                    return;
            }

            var match = VoiceLlmJson.ReadResponse(ClampConfidence(answer.Json), request.Text, request.Grammar, request.Candidates);
            var note = Describe(match) + " model=" + _model.Name + (answer.Detail.Length == 0 ? string.Empty : " " + answer.Detail);
            await Reply(context, StatusCodes.Status200OK, VoiceLlmJson.WriteResponse(match), clock, cancellationToken, note).ConfigureAwait(false);
        }

        public void Dispose()
        {
            _limiter?.Dispose();
        }

        // 構造化した出力の Schema は数の範囲を書けないので、確からしさだけは 0 から 1 に収めてから確かめる。
        internal static string ClampConfidence(string json)
        {
            JsonNode root;
            try
            {
                root = JsonNode.Parse(json);
            }
            catch (JsonException)
            {
                return json;
            }

            if (!(root is JsonObject answer) || !(answer[VoiceLlmJson.ConfidenceItem] is JsonValue value) || !value.TryGetValue<double>(out var confidence))
            {
                return json;
            }

            var clamped = Math.Clamp(confidence, 0d, 1d);
            if (clamped == confidence)
            {
                return json;
            }

            answer[VoiceLlmJson.ConfidenceItem] = clamped;
            return answer.ToJsonString();
        }

        // 上限を超えたら null を返す。ContentLength を書かずに送られても、読んだ量で止める。
        private static async Task<string> ReadBody(HttpRequest request, int maxBytes, CancellationToken cancellationToken)
        {
            if (request.ContentLength > maxBytes)
            {
                return null;
            }

            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int read;
            while ((read = await request.Body.ReadAsync(chunk.AsMemory(), cancellationToken).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > maxBytes)
                {
                    return null;
                }

                buffer.Write(chunk, 0, read);
            }

            return _strictUtf8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }

        private static string Describe(VoiceMatch match)
        {
            if (match.IsAccepted)
            {
                return "intent=" + match.IntentId + " slots=" + match.Slots.Count.ToString(CultureInfo.InvariantCulture) + " confidence="
                    + match.Confidence.ToString("0.00", CultureInfo.InvariantCulture);
            }

            return "refused " + match.Refusal + (match.IntentId == null ? string.Empty : " intent=" + match.IntentId)
                + (match.SlotId == null ? string.Empty : " slot=" + match.SlotId);
        }

        private static string Error(string message)
        {
            return new JsonObject { [ErrorItem] = message }.ToJsonString();
        }

        private static string Milliseconds(Stopwatch clock)
        {
            return clock.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + "ms";
        }

        // 遊ぶ人の言ったことはログに残さず、長さと結果だけを書く。
        private async Task Reply(HttpContext context, int status, string json, Stopwatch clock, CancellationToken cancellationToken, string note = null)
        {
            var line = VoiceIntentApp.LogTag + " " + status.ToString(CultureInfo.InvariantCulture) + " in " + Milliseconds(clock) + ": ";
            if (note != null)
            {
                line += note;
            }
            else if (JsonNode.Parse(json) is JsonObject body && body[ErrorItem] is JsonValue error && error.TryGetValue<string>(out var message))
            {
                line += message;
            }

            _log.WriteLine(line);
            context.Response.StatusCode = status;
            context.Response.ContentType = ContentType;
            try
            {
                await context.Response.WriteAsync(json, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // 待ちきれずに閉じたゲームには返せないので、ログだけ残す。
            }
        }
    }
}
