using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 値の範囲は持たない。範囲は VolumeSettings・ControlSettings・AccessibilitySettings が持ち、ここに写すと片方だけ変わってずれるため。
    public sealed class SettingsMenuSpec
    {
        public const PauseTimeMode DefaultTimeMode = PauseTimeMode.Freeze;

        public const int DefaultVolumeStep = 10;

        public const int DefaultAccessibilityStep = 10;

        public const string LabelKeyPrefix = "settingsMenu.";

        public SettingsMenuSpec(
            IReadOnlyList<SettingsMenuPageSpec> pages = null,
            PauseTimeMode timeMode = DefaultTimeMode,
            IReadOnlyList<string> suspendMaps = null,
            IReadOnlyList<string> keepEnabled = null)
        {
            TimeMode = SpecGuard.Defined(timeMode, nameof(timeMode));
            SuspendMaps = SpecLists.UniqueIds(suspendMaps, nameof(suspendMaps));
            KeepEnabled = SpecLists.UniqueIds(keepEnabled, nameof(keepEnabled));

            var byPage = new SettingsMenuPageSpec[Enum.GetValues(typeof(SettingsMenuPage)).Length];
            if (pages != null)
            {
                foreach (var page in pages)
                {
                    if (page == null)
                    {
                        throw new ArgumentException(nameof(pages) + " must not contain null", nameof(pages));
                    }

                    if (byPage[(int)page.Page] != null)
                    {
                        throw new ArgumentException(nameof(pages) + " lists the " + page.Page + " page twice", nameof(pages));
                    }

                    byPage[(int)page.Page] = page;
                }
            }

            for (var i = 0; i < byPage.Length; i++)
            {
                byPage[i] ??= DefaultPage((SettingsMenuPage)i);
            }

            Pages = Array.AsReadOnly(byPage);
        }

        public static SettingsMenuSpec Default { get; } = new SettingsMenuSpec();

        public PauseTimeMode TimeMode { get; }

        // 空のときに割り当てを変えるマップ (PlayerBindingsOptions.MapName) を止めるのは、キットのゲームの操作がそのマップにまとまっているため。
        public IReadOnlyList<string> SuspendMaps { get; }

        // "Player/Pause" のようにマップの名前も付けて書くのは、別のマップにある同じ名前のアクションと取り違えないため。
        public IReadOnlyList<string> KeepEnabled { get; }

        public IReadOnlyList<SettingsMenuPageSpec> Pages { get; }

        // 視野角と文字の大きさは幅が狭く 10 では数段で端に着き、デッドゾーンは ‰ なので 25 で 2.5% ずつにする。
        public static int DefaultStepOf(ControlValue value)
        {
            switch (SpecGuard.Defined(value, nameof(value)))
            {
                case ControlValue.FieldOfView:
                case ControlValue.UiScale:
                    return 5;
                case ControlValue.StickDeadzone:
                    return 25;
                default:
                    return 10;
            }
        }

        public static SettingsMenuPageSpec DefaultPage(SettingsMenuPage page)
        {
            switch (page)
            {
                case SettingsMenuPage.Pause:
                    return new SettingsMenuPageSpec(page, new[]
                    {
                        SettingsMenuItem.Resume("resume", Label("resume")),
                        SettingsMenuItem.Open("volume", Label("volume"), SettingsMenuPage.Volume),
                        SettingsMenuItem.Open("controls", Label("controls"), SettingsMenuPage.Controls),
                        SettingsMenuItem.Open("bindings", Label("bindings"), SettingsMenuPage.Bindings),
                    });
                case SettingsMenuPage.Volume:
                    return new SettingsMenuPageSpec(page, new[]
                    {
                        SettingsMenuItem.Volume("master", Label("volume.master"), VolumeChannel.Master, DefaultVolumeStep),
                        SettingsMenuItem.Volume("effects", Label("volume.effects"), VolumeChannel.Effects, DefaultVolumeStep),
                        SettingsMenuItem.Volume("music", Label("volume.music"), VolumeChannel.Music, DefaultVolumeStep),
                        SettingsMenuItem.Volume("voice", Label("volume.voice"), VolumeChannel.Voice, DefaultVolumeStep),
                        SettingsMenuItem.Mute("muteMaster", Label("volume.muteMaster"), VolumeChannel.Master),
                        SettingsMenuItem.Reset("reset", Label("reset")),
                        SettingsMenuItem.Back("back", Label("back")),
                    });
                case SettingsMenuPage.Controls:
                    return new SettingsMenuPageSpec(page, new[]
                    {
                        Control("mouseSensitivity", ControlValue.MouseSensitivity),
                        Control("gamepadSensitivity", ControlValue.GamepadSensitivity),
                        SettingsMenuItem.Toggle("invertLookY", Label("controls.invertLookY"), SettingsMenuToggle.InvertLookY),
                        Control("cameraShake", ControlValue.CameraShakeIntensity),
                        SettingsMenuItem.Toggle("rumble", Label("controls.rumble"), SettingsMenuToggle.Rumble),
                        Control("rumbleStrength", ControlValue.RumbleStrength),
                        SettingsMenuItem.Toggle("showSubtitles", Label("controls.showSubtitles"), SettingsMenuToggle.ShowSubtitles),
                        SettingsMenuItem.Toggle("reduceMotion", Label("controls.reduceMotion"), SettingsMenuToggle.ReduceMotion),
                        SettingsMenuItem.AccessibilityItem(
                            "textScale", Label("controls.textScale"), AccessibilityValue.TextScale, DefaultAccessibilityStep),
                        SettingsMenuItem.Reset("reset", Label("reset")),
                        SettingsMenuItem.Back("back", Label("back")),
                    });
                case SettingsMenuPage.Bindings:
                    return new SettingsMenuPageSpec(page, new[]
                    {
                        SettingsMenuItem.Bindings("binding", Label("binding")),
                        SettingsMenuItem.Reset("reset", Label("reset")),
                        SettingsMenuItem.Back("back", Label("back")),
                    });
                default:
                    throw new ArgumentOutOfRangeException(nameof(page), page, "unknown settings menu page");
            }
        }

        public SettingsMenuPageSpec PageOf(SettingsMenuPage page)
        {
            return Pages[(int)SpecGuard.Defined(page, nameof(page))];
        }

        private static SettingsMenuItem Control(string id, ControlValue value)
        {
            return SettingsMenuItem.ControlItem(id, Label("controls." + id), value, DefaultStepOf(value));
        }

        private static string Label(string name)
        {
            return LabelKeyPrefix + name;
        }
    }
}
