namespace RailShooter.Core
{
    public enum EnemyMotion
    {
        // 道筋に沿って、出た所の横と縦のずれを保ったまま Speed で進む。負なら自機の方へ戻ってくる。
        Formation,

        // 出た道のりに留まり、出た側の反対へ横に Speed で横切る。
        Cross,

        // 出た所に据わって動かない。
        Turret,
    }
}
