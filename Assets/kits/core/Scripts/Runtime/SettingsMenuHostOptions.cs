using GameKit.Core;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    public sealed class SettingsMenuHostOptions
    {
        // keyPrefix に既定値を置かないのは、既定の保存先のキー ("Shooter." で始まるもの) をキット同士で共有して設定が混ざらないようにするため。
        // actions が null なら InputSystem.actions を、bindings が null なら PlayerBindings.Options を使う。
        // controlDefaults と game が null なら AppliedControlSettings.Options にゲームが入れた既定値と形式を使う。
        // rebinds は割り当ての読み書きを PlayerBindings 以外に任せたいときに渡し、null なら actions と bindings から PlayerBindings を作る。
        public SettingsMenuHostOptions(
            string keyPrefix,
            InputActionAsset actions = null,
            PlayerBindingsOptions bindings = null,
            VolumeSettings volumeDefaults = null,
            ControlSettings controlDefaults = null,
            IGameControlSettingsFormat game = null,
            ISettingsMenuBindings rebinds = null)
        {
            Keys = new SettingsMenuKeys(keyPrefix);
            Actions = actions;
            Bindings = bindings;
            VolumeDefaults = volumeDefaults;
            ControlDefaults = controlDefaults;
            Game = game;
            Rebinds = rebinds;
        }

        public SettingsMenuKeys Keys { get; }

        public InputActionAsset Actions { get; }

        public PlayerBindingsOptions Bindings { get; }

        public VolumeSettings VolumeDefaults { get; }

        public ControlSettings ControlDefaults { get; }

        public IGameControlSettingsFormat Game { get; }

        public ISettingsMenuBindings Rebinds { get; }
    }
}
