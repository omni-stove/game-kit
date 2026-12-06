namespace GameKit.Core
{
    // 値の並びは ScreenEffectWeights と ScreenEffectModel の配列の添字に使うので、0 から詰めて並べる。
    public enum ScreenEffectKind
    {
        MotionBlur,
        RadialBlur,
        ChromaticAberration,
        Vignette,
        LensDistortion,
        Flash,
        DepthOfField,
    }
}
