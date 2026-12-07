using System.Threading;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 文法で決まらなかった文字列を LLM に回す口。要求と応答は VoiceLlmJson の形にし、応答は VoiceLlmJson.ReadResponse で確かめてから返す。
    // 送り先やキーは実装が持つ。この口はゲームのサーバーを経由する実装を差し替えるためにある。
    public interface IVoiceIntentLlm
    {
        // 使わない設定やつながらないときは false。false の間は文法の結果をそのまま使う。
        bool IsAvailable { get; }

        // 待ちきれない・失敗したときも例外にせず、断った VoiceMatch (Source は Llm) を返す。取り消されたときだけ OperationCanceledException を投げてよい。
        // どのスレッドで終えてもよく、返す Awaitable は 1 度だけ待たれる。
        Awaitable<VoiceMatch> ResolveAsync(string text, VoiceGrammar grammar, VoiceCandidates candidates, CancellationToken cancellationToken);
    }
}
