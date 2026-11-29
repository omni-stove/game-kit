using System;
using GameKit.Core;
using GameKit.Runtime;

namespace GameKit.Samples.Minimal
{
    // どの文書が何を止めるかは consent.json の Id で決め、サンプルはその Id でテレメトリとクラウドセーブの可否を引く。
    public sealed class MinimalConsent
    {
        public const string EulaId = "minimal.eula";
        public const string TelemetryId = "minimal.telemetry";
        public const string CloudSaveId = "minimal.cloudSave";

        // 同意を待つ機能の保存 (テレメトリ・クラウドセーブ) と分けたスロットにする。同意そのものは同意の前から手元に置ける。
        public const string Slot = "minimal-consent";

        public MinimalConsent(ConsentSpec spec, ISaveStorage storage, Func<long> clock = null, Action<string> warn = null)
        {
            Store = new ConsentStore(spec, storage, Slot, clock, warn);

            // 取り消し (Revoke) や消去 (Clear) のように Answer を通らない変更も、同意を待つ側へ伝える。
            Store.Changed += _ => Changed?.Invoke();
        }

        public event Action Changed;

        public ConsentStore Store { get; }

        // 必須でない文書も最初の 1 度は尋ね、答えるまでは遊びを始めない。黙って断ったことにも、同意したことにもしないため。
        public bool IsAsking => Store.NeedsAnswer;

        public ConsentDocument Current => IsAsking ? Store.Pending[0] : null;

        // 尋ねている文書が何番目か (1 から)。文書を答えるたびに Pending が縮むので、表の中の位置で数える。
        public int CurrentNumber
        {
            get
            {
                var current = Current;
                if (current == null)
                {
                    return 0;
                }

                var documents = Store.Spec.Documents;
                for (var i = 0; i < documents.Count; i++)
                {
                    if (ReferenceEquals(documents[i], current))
                    {
                        return i + 1;
                    }
                }

                return 0;
            }
        }

        public int DocumentCount => Store.Spec.Documents.Count;

        // 必須の文書を断っている間は、ほかの文書に同意していても何も送らない。
        public bool TelemetryAllowed => Store.AllRequiredGranted && Store.IsGranted(TelemetryId);

        public bool CloudSaveAllowed => Store.AllRequiredGranted && Store.IsGranted(CloudSaveId);

        public bool Answer(bool accept)
        {
            var current = Current;
            if (current == null)
            {
                return false;
            }

            if (accept)
            {
                Store.Accept(current.Id);
            }
            else
            {
                Store.Decline(current.Id);
            }

            return true;
        }
    }
}
