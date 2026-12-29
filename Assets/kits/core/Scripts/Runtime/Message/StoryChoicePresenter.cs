using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Runtime
{
    // スクリプトが出した選択肢を ChoiceView に見せ、上下で選び、決定で選んだ分岐へ進める。
    // 鳴らす音とログはゲームごとに違うので、Moved と Choosing を受けた呼び手が足す。
    public sealed class StoryChoicePresenter
    {
        private readonly Func<ChoiceView> _createView;
        private ChoiceView _view;
        private TextLookup _text = new TextLookup(null);

        // 部品に今見せているか。閉じているのに Hide を呼び直さないため。
        private bool _shown;

        // createView は部品が要るときに 1 度だけ呼ぶ。選択肢を 1 度も出さなければ部品を作らない。
        public StoryChoicePresenter(Func<ChoiceView> createView)
        {
            _createView = createView ?? throw new ArgumentNullException(nameof(createView));
        }

        // 指す選択肢を動かした。
        public event Action Moved;

        // 選んだ選択肢の番号と中身。スクリプトを選んだ分岐へ進める前に、部品を閉じてから知らせる。
        public event Action<int, StoryOption> Choosing;

        // つないでいるスクリプト。つないでいなければ null
        public StoryScriptRunner Runner { get; private set; }

        public bool IsChoosing => Runner != null && Runner.State == StoryRunnerState.Choice;

        // Runner.Options の中の今指している番号
        public int Selected { get; private set; }

        public ChoiceView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _createView() ?? throw new InvalidOperationException("the choice view factory returned null");
                    _view.Hide();
                    _shown = false;
                }

                return _view;
            }
        }

        // 選択肢の文をこれで引く。見せている選択肢も引き直す。
        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            Show();
        }

        // 前のスクリプトを外して runner の選択肢を受ける。選んでいる途中のスクリプトなら、すぐに選択肢を見せる。
        public void Attach(StoryScriptRunner runner)
        {
            if (runner == null)
            {
                throw new ArgumentNullException(nameof(runner));
            }

            Release();
            Runner = runner;
            runner.ChoicesShown += OnChoicesShown;
            Show();
        }

        // スクリプトを外し、見せている選択肢を閉じる。
        public void Release()
        {
            Forget();
            Selected = 0;
            Hide();
        }

        // 部品に触らずにスクリプトだけを外す。部品も一緒に壊れている最中の OnDestroy から呼ぶ。
        public void Forget()
        {
            if (Runner == null)
            {
                return;
            }

            Runner.ChoicesShown -= OnChoicesShown;
            Runner = null;
        }

        // 端で止めずに反対の端へ回す。選択肢が少ないので、戻るより回る方が早いため。選んでいなければ false を返す。
        public bool Move(int step)
        {
            if (!IsChoosing || Runner.Options.Count == 0)
            {
                return false;
            }

            Selected = MenuFocus.Move(Selected, step, Runner.Options.Count);
            Moved?.Invoke();
            Show();
            return true;
        }

        // 指している選択肢を選ぶ。選んでいなければ false を返す。
        public bool Choose()
        {
            if (!IsChoosing || Runner.Options.Count == 0)
            {
                return false;
            }

            return Choose(Math.Min(Math.Max(Selected, 0), Runner.Options.Count - 1));
        }

        public bool Choose(int index)
        {
            if (!IsChoosing)
            {
                return false;
            }

            var runner = Runner;
            if (index < 0 || index >= runner.Options.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must be one of the options");
            }

            var option = runner.Options[index];

            // 選んだ先ですぐに次の選択肢やスクリプトの終わりが来てもよいよう、選ぶ前に閉じて知らせる。
            Hide();
            Choosing?.Invoke(index, option);
            runner.Choose(index);
            return true;
        }

        // 選んでいる間は部品に渡し直し、選んでいなければ閉じる。
        public void Show()
        {
            if (!IsChoosing)
            {
                Hide();
                return;
            }

            View.ShowRuby(ChoiceView.RubyTextsOf(Runner.Options, _text), Selected);
            _shown = true;
        }

        public void Hide()
        {
            if (_shown && _view != null)
            {
                _view.Hide();
            }

            _shown = false;
        }

        private void OnChoicesShown(IReadOnlyList<StoryOption> options)
        {
            Selected = 0;
            Show();
        }
    }
}
