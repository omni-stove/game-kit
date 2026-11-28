namespace GameKit.Core
{
    // どのジャンルでも使う値だけを持つ。ゲームに固有の値 (照準時の感度など) は、ゲームが IGameControlSettings の側に持つ。
    public enum ControlValue
    {
        MouseSensitivity,

        GamepadSensitivity,

        FieldOfView,

        MasterVolume,

        EffectsVolume,

        CameraShakeIntensity,

        StickDeadzone,

        RumbleStrength,

        UiScale,

        MusicVolume,
    }
}
