using System;

namespace GameKit.Runtime
{
    // KitHost が用意してつなぐ部品。外した部品は作らず、シーンに置いてあってもつながない。
    [Flags]
    public enum KitHostParts
    {
        None = 0,
        Sounds = 1 << 0,
        Feedback = 1 << 1,
        ScreenEffects = 1 << 2,

        // FeedbackPlayer のヒットストップで時間を遅くするのを許す決まり (TimeScaleArbiter.ApplyRules)。曲に合わせるゲームは外す。
        HitStop = 1 << 3,
        Music = 1 << 4,
        SpeechDucking = 1 << 5,
        PauseMenu = 1 << 6,
        AutoPause = 1 << 7,
        PauseScreen = 1 << 8,
        TouchControls = 1 << 9,
        ButtonGlyphs = 1 << 10,
        Accessibility = 1 << 11,
        SceneTransitions = 1 << 12,

        All = Sounds | Feedback | ScreenEffects | HitStop | Music | SpeechDucking | PauseMenu | AutoPause | PauseScreen | TouchControls | ButtonGlyphs | Accessibility | SceneTransitions,
    }
}
