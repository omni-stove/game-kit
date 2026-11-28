namespace GameKit.Core
{
    public interface IBossPhase
    {
        string Id { get; }

        BossPhaseTrigger Trigger { get; }
    }
}
