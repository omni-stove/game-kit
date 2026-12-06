using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // ゲームの中継サーバー (dotnet/Voice.Intent.Server) に送る LLM の口。送り先と待つ秒と使うかどうかは VoiceLlmRelaySpec で決める。
    public sealed class HttpVoiceIntentLlm : IVoiceIntentLlm, IDisposable
    {
        private readonly VoiceLlmRelayClient _client;

        public HttpVoiceIntentLlm(VoiceLlmRelaySpec spec, HttpMessageHandler handler = null)
        {
            _client = new VoiceLlmRelayClient(spec, handler);
        }

        public VoiceLlmRelaySpec Spec => _client.Spec;

        public bool IsAvailable => _client.IsEnabled;

        public async Task<VoiceMatch> ResolveAsync(string text, VoiceGrammar grammar, VoiceCandidates candidates, CancellationToken cancellationToken)
        {
            var result = await _client.ResolveAsync(text, grammar, candidates, cancellationToken);
            if (result.Failure != null)
            {
                Debug.LogWarning(VoiceCommandLog.LlmRelayFailed(Spec.Endpoint, result.Match.Refusal, result.Failure));
            }

            return result.Match;
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }
}
