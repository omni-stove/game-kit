namespace GameKit.Core
{
    public sealed class ReplaySpec
    {
        public const float DefaultFreeSpeed = DeathCamFraming.DefaultFreeSpeed;

        public const int DefaultMaxReplays = 20;

        public const float DefaultKillCamSpeed = 1f;

        public static ReplaySpec Default { get; } = new ReplaySpec();

        // 再生の自由カメラを倒し切ったときの速さ (m/s)
        public float FreeSpeed { get; }

        // 保存先に残すリプレイの数。新しく記録するときに古いものから消してこの数に収める
        public int MaxReplays { get; }

        // キルカムの再生の速さ (1 で記録どおり、0.5 で半分の速さ)。止めたままでは終わらないので 0 は受け付けない
        public float KillCamSpeed { get; }

        // 引数名は JSON の項目名と同じにして、例外の ParamName をそのまま項目名として返せるようにする (ReplayJson が返す)。
        public ReplaySpec(float freeSpeed = DefaultFreeSpeed, int maxReplays = DefaultMaxReplays, float killCamSpeed = DefaultKillCamSpeed)
        {
            FreeSpeed = SpecGuard.NonNegativeFinite(freeSpeed, nameof(freeSpeed));
            MaxReplays = SpecGuard.AtLeast(maxReplays, 1, nameof(maxReplays));
            KillCamSpeed = SpecGuard.PositiveFinite(killCamSpeed, nameof(killCamSpeed));
        }
    }
}
