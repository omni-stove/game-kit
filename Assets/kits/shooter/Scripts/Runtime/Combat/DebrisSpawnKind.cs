namespace Shooter.Runtime
{
    // Synced を Destroyed と分けるのは、受け取る側がダメージのような権威側だけの処理を同期の破片で行わないようにするため。
    public enum DebrisSpawnKind
    {
        Destroyed,
        Collapsed,
        Synced,
    }
}
