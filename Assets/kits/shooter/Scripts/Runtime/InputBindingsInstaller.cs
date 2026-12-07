using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // GameKit.Runtime の PlayerBindings・KeySharing・DeathCamView はシューターのアクションマップも調整値も体の部品も知らないので、ここで渡す。
    public static class InputBindingsInstaller
    {
        public const string MapName = PlayerBindingsOptions.DefaultMapName;

        // 文字入力・通話・開発用の表示と、覗き込みの左右は、ゲームパッドの割り当てを持たせずキーボードの行だけを出す。
        // ほかのアクションはボタンが空いていなくても空のゲームパッドの割り当てを持ち、プレイヤーや GamepadLayout がボタンを入れられる。
        private static readonly string[] _keyboardOnlyActions = { "NetStats", "LeanLeft", "LeanRight", "Chat", "TeamChat", "PushToTalk" };

        private static readonly string[] _buttons =
        {
            "Jump", "Sprint", "Crouch", "Prone", "Attack", "Aim", "Reload", "SwitchAmmoType", "CycleMagnification", "HoldBreath", "Melee", "Interact", "Next", "Previous", "Cover", "SwapShoulder",
            "Dodge", "Grenade", "SwitchGrenade", "Ability1", "Ability2", "Ping", "SquadCommand", "Scoreboard", "NetStats", "Inventory", "UseStreak", "SwitchStreak",
            "LeanLeft", "LeanRight", "Chat", "TeamChat", "PushToTalk", "Emote", "Countermeasure", "Holster", "WeaponLight",
        };

        public static PlayerBindingsOptions Options { get; } = new PlayerBindingsOptions(MapName, BuildSlots());

        public static void Install()
        {
            PlayerBindings.Configure(Options);
            KeySharing.Configure(() => KitTuning.KeySharing);
            DeathCamView.ConfigureRig(ShooterCameraRig.Of);
        }

        private static IReadOnlyList<RebindSlot> BuildSlots()
        {
            var slots = new List<RebindSlot>();
            foreach (var part in new[] { "up", "down", "left", "right" })
            {
                slots.Add(new RebindSlot("Move", InputDeviceKind.KeyboardMouse, part));
            }

            foreach (var action in _buttons)
            {
                slots.Add(new RebindSlot(action, InputDeviceKind.KeyboardMouse));
                if (Array.IndexOf(_keyboardOnlyActions, action) < 0)
                {
                    slots.Add(new RebindSlot(action, InputDeviceKind.Gamepad));
                }
            }

            return slots;
        }

        // 最初のシーンの部品が Awake で割り当てやキー共有を引く前に渡しておくため、ControlSettingsInstaller と同じく AfterAssembliesLoaded で入れる。
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void InstallOnLoad()
        {
            Install();
        }
    }
}
