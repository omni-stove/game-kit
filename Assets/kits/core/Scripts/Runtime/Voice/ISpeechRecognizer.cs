using System.Threading;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 音声を文字にする口。whisper.cpp などの実装は差し替えられ、テストでは FixedSpeechRecognizer を使う。
    // 実装は重い処理をメインスレッドの外 (Awaitable.BackgroundThreadAsync など) でしてよく、どのスレッドで終えてもよい。待つ側がメインスレッドに戻ってから続ける。
    public interface ISpeechRecognizer
    {
        // プラグインやモデルが無く使えないときは false で、UnavailableReason に理由を入れる。使えない間は RecognizeAsync を呼ばない。
        bool IsAvailable { get; }

        string UnavailableReason { get; }

        // language は設定で選んだ言語。実装が言語を聞き分けたときは、結果の言語で返す。
        // 失敗は例外でなく SpeechRecognition.Failed で返す。取り消されたときだけ OperationCanceledException を投げてよい。
        // 返す Awaitable は 1 度だけ待たれる。
        Awaitable<SpeechRecognition> RecognizeAsync(VoiceUtterance utterance, GameLanguage language, CancellationToken cancellationToken);
    }
}
