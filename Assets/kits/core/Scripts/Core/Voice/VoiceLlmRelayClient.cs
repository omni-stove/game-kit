using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GameKit.Core
{
    // 文法で決まらなかった文を、ゲームの中継サーバーに HTTP で送って命令にする。API キーを端末に置かないため、LLM には直に送らない。
    public sealed class VoiceLlmRelayClient : IDisposable
    {
        public const string ContentType = "application/json";

        // 応答は命令と枠の Id だけなので、これを超える本文は中継の誤りとみなして読まない。
        public const int MaxResponseBytes = 64 * 1024;

        // ログに載せる中継の失敗の本文の長さ。
        private const int _detailLength = 200;

        private static readonly UTF8Encoding _encoding = new UTF8Encoding(false);

        private readonly HttpClient _client;
        private bool _disposed;

        public VoiceLlmRelayClient(VoiceLlmRelaySpec spec, HttpMessageHandler handler = null)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));

            // テストから渡す送り口は呼んだ側が持つので、ここでは閉じない
            _client = handler == null ? new HttpClient() : new HttpClient(handler, false);

            // 時間切れは 1 回ごとに Spec の秒で決めるので、HttpClient の既定 (100 秒) では切らせない
            _client.Timeout = Timeout.InfiniteTimeSpan;
            _client.MaxResponseContentBufferSize = MaxResponseBytes;
        }

        public VoiceLlmRelaySpec Spec { get; }

        public bool IsEnabled => Spec.Enabled && !_disposed;

        // 届かない・待ちきれない・失敗が返ったときも例外にせず、断った結果と理由を返す。取り消されたときだけ OperationCanceledException を投げる。
        public async Task<VoiceLlmRelayResult> ResolveAsync(string text, VoiceGrammar grammar, VoiceCandidates candidates, CancellationToken cancellationToken)
        {
            var body = VoiceLlmJson.WriteRequest(text, grammar, candidates);
            var said = VoiceText.Normalize(text);
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsEnabled)
            {
                return Failed(VoiceRefusal.LlmFailed, said, _disposed ? "the relay client is disposed" : "the relay is disabled");
            }

            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(Spec.TimeoutSeconds)))
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token))
            {
#pragma warning disable CA1031 // 送り口の例外は種類が多く (名前解決・接続・TLS・閉じた送り口・対応していない機種)、どれでも命令を断るだけで声の入力は続けるため
                try
                {
                    using (var content = new StringContent(body, _encoding, ContentType))
                    using (var request = new HttpRequestMessage(HttpMethod.Post, Spec.EndpointUri) { Content = content })
                    using (var response = await _client.SendAsync(request, linked.Token).ConfigureAwait(false))
                    {
                        var answer = response.Content == null ? string.Empty : await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!response.IsSuccessStatusCode)
                        {
                            // 中継が LLM を待ちきれなかったときは 504 で返すので、ゲーム側の時間切れと同じ理由にそろえる。
                            var status = (int)response.StatusCode;
                            var refusal = response.StatusCode == HttpStatusCode.GatewayTimeout ? VoiceRefusal.LlmTimeout : VoiceRefusal.LlmFailed;
                            return Failed(refusal, said, "HTTP " + status.ToString(CultureInfo.InvariantCulture) + Detail(answer));
                        }

                        var match = VoiceLlmJson.ReadResponse(answer, text, grammar, candidates);
                        var failure = match.Refusal == VoiceRefusal.InvalidResponse ? "the relay answered with an invalid response" + Detail(answer) : null;
                        return new VoiceLlmRelayResult(match, failure);
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception) when (timeout.IsCancellationRequested)
                {
                    return Failed(
                        VoiceRefusal.LlmTimeout,
                        said,
                        "no answer within " + Spec.TimeoutSeconds.ToString("0.##", CultureInfo.InvariantCulture) + "s");
                }
                catch (Exception e)
                {
                    return Failed(VoiceRefusal.LlmFailed, said, e.GetType().Name + ": " + Innermost(e));
                }
#pragma warning restore CA1031
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _client.Dispose();
        }

        private static VoiceLlmRelayResult Failed(VoiceRefusal refusal, string said, string failure)
        {
            return new VoiceLlmRelayResult(VoiceMatch.Refused(VoiceMatchSource.Llm, refusal, said), failure);
        }

        // 接続を断られたときなどは外側の例外の文が「送れなかった」だけなので、わけの分かる内側の文を添える。
        private static string Innermost(Exception e)
        {
            var message = e.Message;
            var inner = e.InnerException;
            while (inner != null)
            {
                if (!string.IsNullOrWhiteSpace(inner.Message))
                {
                    message = e.Message + " (" + inner.Message + ")";
                }

                inner = inner.InnerException;
            }

            return message;
        }

        private static string Detail(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            var line = body.Replace('\r', ' ').Replace('\n', ' ').Trim();
            return ": " + (line.Length > _detailLength ? line.Remove(_detailLength) + "..." : line);
        }
    }
}
