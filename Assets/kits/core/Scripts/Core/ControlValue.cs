namespace GameKit.Core
{
    // どのジャンルでも使う値だけを持つ。ゲームに固有の値 (照準時の感度など) は、ゲームが IGameControlSettings の側に持つ。
    // 音量は持たない。分類ごとの音量は VolumeSettings だけが持ち、二つの設定が AudioListener や AudioMixer を上書きし合わないようにする。
    public enum ControlValue
    {
        MouseSensitivity,

        GamepadSensitivity,

        FieldOfView,

        CameraShakeIntensity,

        StickDeadzone,

        RumbleStrength,

        UiScale,
    }
}
