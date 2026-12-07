namespace GameKit.Runtime
{
    public sealed class CutscenePlayOptions
    {
        public static CutscenePlayOptions Default { get; } = new CutscenePlayOptions();

        // fromShotId と toShotId は再生するショットの範囲 (両端を含む)。null なら最初と最後のショット。
        public CutscenePlayOptions(string fromShotId = null, string toShotId = null, bool blendFromCamera = false, bool hold = false)
        {
            FromShotId = fromShotId;
            ToShotId = toShotId;
            BlendFromCamera = blendFromCamera;
            Hold = hold;
        }

        public string FromShotId { get; }

        public string ToShotId { get; }

        // 今のカメラの姿勢から、最初のショットへそのショットの Blend で入る。
        public bool BlendFromCamera { get; }

        // 終わってもカメラを戻さず、最後の姿勢で止めておく。戻すのは CutscenePlayer.Release。
        public bool Hold { get; }
    }
}
