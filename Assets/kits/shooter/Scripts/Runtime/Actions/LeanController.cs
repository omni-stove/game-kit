using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 傾けられるか (カバー中・壁など) は移動の Core (LeanStep) が決めるので、ここでは向きだけを出す。
    // PlayerActionReader (DefaultExecutionOrder 100) がその LateUpdate で読んだ押下を、同じフレームのうちに使う。
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(110)]
    public sealed class LeanController : MonoBehaviour
    {
        [SerializeField, Tooltip("操作設定 (アクセシビリティの押し方) に傾きの押し方が無いときに、押している間だけ傾けるか (Hold)、押すたびに切り替えるか (Toggle)")]
        private HoldMode _mode = HoldMode.Hold;

        private LeanInput _buttons;
        private PlayerActionReader _reader;
        private ControlSettings _controlSettings;
        private bool _listeningToSettings;

        // 読むと今効いている押し方 (操作設定にあればそれ、無ければ DefaultMode)。
        // 入れると DefaultMode を変えるのは、LeanActionInstaller などが部品の押し方として入れてきた値を、プレイヤーが選んだ押し方で上書きさせないため。
        public HoldMode Mode
        {
            get => Buttons.Mode;
            set => DefaultMode = value;
        }

        public HoldMode DefaultMode
        {
            get => _mode;
            set
            {
                if (value != HoldMode.Hold && value != HoldMode.Toggle)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "unknown hold mode");
                }

                _mode = value;
                ApplyMode();
            }
        }

        // 設定画面を開かない Edit Mode のテストやボットが、AppliedControlSettings を書き換えずに押し方を渡せるようにする。
        public ControlSettings ControlSettings
        {
            get => _controlSettings ?? AppliedControlSettings.Current;
            set
            {
                _controlSettings = value ?? throw new ArgumentNullException(nameof(value));
                ApplyMode();
            }
        }

        public PlayerActionReader Reader
        {
            get => _reader;
            set => _reader = value;
        }

        public int Lean => isActiveAndEnabled ? Buttons.Lean : 0;

        private LeanInput Buttons => _buttons ?? (_buttons = new LeanInput(ResolveMode()));

        public CharacterMotorInput ApplyTo(CharacterMotorInput input)
        {
            return input.WithLean(Lean);
        }

        public int Tick(PlayerCommands held, PlayerCommands pressed)
        {
            return Buttons.Update(
                (held & PlayerCommands.LeanLeft) != 0,
                (pressed & PlayerCommands.LeanLeft) != 0,
                (held & PlayerCommands.LeanRight) != 0,
                (pressed & PlayerCommands.LeanRight) != 0);
        }

        public void Release()
        {
            Buttons.Release();
        }

        private void OnEnable()
        {
            if (!_listeningToSettings)
            {
                AppliedControlSettings.Changed += HandleSettingsChanged;
                _listeningToSettings = true;
            }

            ApplyMode();
        }

        private void OnDisable()
        {
            if (_listeningToSettings)
            {
                AppliedControlSettings.Changed -= HandleSettingsChanged;
                _listeningToSettings = false;
            }

            // 無効の間は読まないので、Toggle で傾けたまま戻ってこないよう解除しておく。
            Release();
        }

        private void HandleSettingsChanged(ControlSettings settings)
        {
            _controlSettings = settings;
            ApplyMode();
        }

        private HoldMode ResolveMode()
        {
            return HoldActionKeys.ModeOf(ControlSettings, HoldActionKeys.Lean, _mode);
        }

        private void ApplyMode()
        {
            Buttons.Mode = ResolveMode();
        }

        private void LateUpdate()
        {
            if (_reader == null)
            {
                _reader = GetComponent<PlayerActionReader>();
            }

            if (_reader == null || !_reader.isActiveAndEnabled)
            {
                Release();
                return;
            }

            // ポーズ画面のボタンを押したつもりで傾かないよう、開いている間は押していないことにする。
            if (GameUi.IsPauseOpen)
            {
                Tick(PlayerCommands.None, PlayerCommands.None);
                return;
            }

            Tick(_reader.HeldCommands, _reader.PressedCommands);
        }
    }
}
