using System;

namespace GameKit.Core
{
    // 文法で決まらなかった文を LLM に回すときの、ゲームの中継サーバーへの送り方。API キーはここに持たず、中継サーバーだけが持つ。
    public sealed class VoiceLlmRelaySpec
    {
        // 使うと決めたゲームだけが送るよう、既定では送らない。
        public const bool DefaultEnabled = false;

        // dotnet/Voice.Intent.Server を手元で起動したときの送り先。
        public const string DefaultEndpoint = "http://127.0.0.1:8790/voice/intent";

        // 中継サーバーが LLM を待つ既定の秒 (5 秒) より長くし、中継が時間切れを理由付きで返す方を先に受け取る。
        public const float DefaultTimeoutSeconds = 6f;

        // 声の命令は待たせるほど役に立たないので、これより長くは待たない。
        public const float MaxTimeoutSeconds = 60f;

        public static readonly VoiceLlmRelaySpec Default = new VoiceLlmRelaySpec();

        public VoiceLlmRelaySpec(bool enabled = DefaultEnabled, string endpoint = DefaultEndpoint, float timeoutSeconds = DefaultTimeoutSeconds)
        {
            Enabled = enabled;
            Endpoint = endpoint?.Trim() ?? string.Empty;
            if (Endpoint.Length == 0)
            {
                if (enabled)
                {
                    throw new ArgumentException(nameof(endpoint) + " must not be empty while the relay is enabled", nameof(endpoint));
                }
            }
            else if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException(nameof(endpoint) + " must be an absolute http or https URL: '" + Endpoint + "'", nameof(endpoint));
            }
            else
            {
                EndpointUri = uri;
            }

            TimeoutSeconds = SpecGuard.PositiveFinite(timeoutSeconds, nameof(timeoutSeconds));
            if (TimeoutSeconds > MaxTimeoutSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), timeoutSeconds, nameof(timeoutSeconds) + " must be at most " + MaxTimeoutSeconds);
            }
        }

        // false の間は文法で決まらなかった文を断ったままにし、どこにも送らない。
        public bool Enabled { get; }

        public string Endpoint { get; }

        // Endpoint が空なら null。
        public Uri EndpointUri { get; }

        // 送ってからこの秒のうちに答えが無ければ、LlmTimeout で断る。
        public float TimeoutSeconds { get; }
    }
}
