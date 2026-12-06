using GameKit.Core;

namespace Brawler.Core
{
    // 画面に出す文は持たず、ゲームが種類と Id から作る。止めた結果は HitStop.Format でログに出せるよう持たせる。
    public readonly struct BrawlEvent
    {
        public BrawlEvent(BrawlEventKind kind, int actor, int target, string moveId, int amount, HitStopResult hitStop = default)
        {
            Kind = kind;
            Actor = actor;
            Target = target;
            MoveId = moveId;
            Amount = amount;
            HitStop = hitStop;
        }

        public BrawlEventKind Kind { get; }

        public int Actor { get; }

        public int Target { get; }

        public string MoveId { get; }

        public int Amount { get; }

        public HitStopResult HitStop { get; }
    }
}
