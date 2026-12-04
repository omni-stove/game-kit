namespace Shooter.Core
{
    // 先頭を既定にするのは、ルールが届く前の MatchRulesSync (default) でも既定の振る舞いになるようにするため。
    public enum SprintWhileAiming
    {
        CancelsAim,

        Blocked,

        Both,
    }
}
