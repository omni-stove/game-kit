namespace GameKit.Core
{
    // ControlValue に入れないのは、既存の設定画面が ControlValue をすべて並べるため、足すとまだつながない画面に項目が出てしまうから。
    public enum AccessibilityValue
    {
        SubtitleSize,

        SubtitleBackgroundOpacity,

        TextScale,

        ReducedMotionScale,
    }
}
