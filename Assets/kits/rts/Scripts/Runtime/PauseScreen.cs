using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rts.Runtime
{
    // KitHost の SettingsMenuScreen を使わないのは、その既定の開くキーが Esc で、建物の配置や選択を取り消す前にポーズを開いてしまうため。
    // 開くのは Bootstrap (取り消すものが無いときの Esc) と KitHost (Pause のアクション) に任せ、ここは開いている画面の操作だけを読む。
    [DisallowMultipleComponent]
    public sealed class PauseScreen : MonoBehaviour
    {
        private readonly List<InputAction> _ownActions = new List<InputAction>();
        private SettingsMenuPresenter _presenter;
        private InputAction _navigate;
        private InputAction _submit;
        private InputAction _cancel;

        // Show の後に使える。
        public SettingsMenuPresenter Presenter => _presenter;

        // text はゲームの文の表を返す。null なら core の既定の文だけを出す。
        public void Show(SettingsMenuHost host, Func<ITextSource> text = null)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            End();
            _presenter = new SettingsMenuPresenter(host, CreateView, CreateConfirmView);
            _presenter.Use(text, SystemLanguage);
            _navigate = Own(SettingsMenuScreen.CreateNavigateAction());
            _submit = Own(SettingsMenuScreen.CreateButtonAction("Submit", SettingsMenuScreen.DefaultSubmitPaths));
            _cancel = Own(SettingsMenuScreen.CreateButtonAction("Cancel", SettingsMenuScreen.DefaultCancelPaths));
            if (isActiveAndEnabled)
            {
                EnableOwn();
            }
        }

        // 開いた最初のページの戻るで閉じる。閉じているときは何もしない。
        public bool Handle(Vector2 navigate, bool submit, bool cancel, float time)
        {
            return _presenter != null && _presenter.Handle(new SettingsMenuInput(navigate, submit, cancel, false, time));
        }

        // 映すのをやめ、自前のアクションを片付ける。OnDestroy もここを通る。EditMode では OnDestroy が呼ばれないので、テストはここで終える。
        public void End()
        {
            _presenter?.Dispose();
            _presenter = null;
            foreach (var action in _ownActions)
            {
                action.Disable();
                action.Dispose();
            }

            _ownActions.Clear();
            _navigate = null;
            _submit = null;
            _cancel = null;
        }

        private static GameLanguage SystemLanguage()
        {
            return GameLanguages.Current.ForSystemLanguage(Application.systemLanguage.ToString());
        }

        private static bool Pressed(InputAction action)
        {
            return action != null && action.enabled && action.WasPressedThisFrame();
        }

        private void OnEnable()
        {
            EnableOwn();
        }

        private void OnDisable()
        {
            foreach (var action in _ownActions)
            {
                action.Disable();
            }
        }

        private void OnDestroy()
        {
            End();
        }

        private void Update()
        {
            if (_presenter == null)
            {
                return;
            }

            var navigate = _navigate != null && _navigate.enabled ? _navigate.ReadValue<Vector2>() : Vector2.zero;
            Handle(navigate, Pressed(_submit), Pressed(_cancel), Time.unscaledTime);
        }

        private void EnableOwn()
        {
            foreach (var action in _ownActions)
            {
                action.Enable();
            }
        }

        private InputAction Own(InputAction action)
        {
            _ownActions.Add(action);
            return action;
        }

        private SettingsMenuView CreateView()
        {
            var standIn = new GameObject(SettingsMenuScreen.StandInName);
            standIn.transform.SetParent(transform, false);
            return standIn.AddComponent<StandInSettingsMenuView>();
        }

        private ConfirmDialogView CreateConfirmView()
        {
            var standIn = new GameObject(ConfirmDialogPresenter.StandInName);
            standIn.transform.SetParent(transform, false);
            return standIn.AddComponent<StandInConfirmDialogView>();
        }
    }
}
