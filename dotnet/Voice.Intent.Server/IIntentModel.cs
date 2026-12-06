using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;

namespace Voice.Intent.Server
{
    // テストで Claude API を呼ばずに中継を確かめられるよう、LLM を差し替える口にする。
    internal interface IIntentModel
    {
        string Name { get; }

        // 取り消されたときだけ OperationCanceledException を投げる。
        Task<IntentModelAnswer> ChooseAsync(VoiceLlmRequest request, CancellationToken cancellationToken);
    }
}
