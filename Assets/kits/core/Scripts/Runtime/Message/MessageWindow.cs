using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 台詞を進める StoryScriptRunner と、文字送り・バックログ・既読・オート・スキップを決める MessageFlow を、差し替えできる窓につなぐ。
    // 入力の割り当てはゲームごとに違うので持たず、決定やクリックからゲームが Press を呼ぶ。
    [DisallowMultipleComponent]
    public sealed class MessageWindow : MonoBehaviour
    {
        public const string LogTag = "[Message]";

        public const string StandInName = "MessageWindow (stand-in)";

        [SerializeField, Tooltip("話者名・本文・送り待ちの印を出す窓の Prefab (MessageWindowView を持つ)。空ならキットの仮の窓を OnGUI で描く")]
        private AssetOverride<MessageWindowView> _windowPrefab;

        [SerializeField, Tooltip("文字送り・バックログ・オート・スキップの JSON。空なら Resources/" + MessageJson.ResourcePath + " から読み、それも無ければ既定値で動く")]
        private AssetOverride<TextAsset> _tuning;

        private MessageFlow _flow;
        private MessageWindowView _view;
        private TextLookup _text = new TextLookup(null);
        private AccessibilitySettings _accessibility = AccessibilitySettings.Default;
        private StoryScriptRunner _runner;

        // 台詞を 1 つでも見せてから、スクリプトを終えるか外すまで true。選択肢や待ちの間も窓を残すのに使う。
        private bool _shown;
        private RubyText _speaker = RubyText.Empty;
        private RubyText _body = RubyText.Empty;

        // 毎フレーム同じ文で窓を作り直さないよう、窓に渡した物を覚えておき、変わったときだけ渡す。
        private bool _viewVisible;
        private int _viewLength = -1;
        private bool _viewWaiting;

        // 台詞に入ったときに知らせる。表情 (StoryLine.ExpressionId) や声はゲームがここで替える。
        public event Action<StoryLine> LineStarted;

        public MessageFlow Flow
        {
            get
            {
                if (_flow == null)
                {
                    _flow = new MessageFlow(LoadSpec());
                    _flow.SkipStopped += OnSkipStopped;
                }

                return _flow;
            }
        }

        public Backlog Backlog => Flow.Backlog;

        public StoryReadLog ReadLog => Flow.ReadLog;

        public StoryScriptRunner Runner => _runner;

        public bool Auto
        {
            get => Flow.Auto;
            set => Flow.Auto = value;
        }

        public MessageSkipMode Skip
        {
            get => Flow.Skip;
            set => Flow.Skip = value;
        }

        public MessageWindowView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _windowPrefab.Instantiate(transform, CreateStandIn);
                    _view.Use(_accessibility);
                    _view.Hide();
                }

                return _view;
            }
        }

        // 設定の保存はゲームが持つので、今の設定はゲームが渡す。窓をまだ作っていなければ、作るときに渡す。
        public AccessibilitySettings Accessibility
        {
            get => _accessibility;
            set
            {
                _accessibility = value ?? throw new ArgumentNullException(nameof(value));
                if (_view != null)
                {
                    _view.Use(_accessibility);
                }
            }
        }

        public static MessageSpec ReadSpec(string text, string sourceName)
        {
            // 誤りで物語を止めず、既定の速さで続けて誤りの場所をログに残す。
            return TuningAssets.ReadOr(text, sourceName, MessageJson.Parse, MessageSpec.Default, message => Debug.LogError($"{LogTag} {message}; using the built-in defaults"));
        }

        // 既読とバックログをシーンをまたいで持ち続けるときは、ゲームが持つ MessageFlow を渡す。
        public void Use(MessageFlow flow)
        {
            if (flow == null)
            {
                throw new ArgumentNullException(nameof(flow));
            }

            if (_flow != null)
            {
                _flow.SkipStopped -= OnSkipStopped;
            }

            _flow = flow;
            _flow.SkipStopped += OnSkipStopped;
            _viewLength = -1;
            Show(_runner);
        }

        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            _viewLength = -1;
            if (Flow.HasLine)
            {
                _speaker = SpeakerOf(Flow.Line);
                _body = RubyText.Parse(_text.Get(Flow.Line.LineKey));
                Flow.Typewriter.Begin(_body.Body);
                Flow.Typewriter.Complete();
            }

            Refresh();
        }

        public void Bind(StoryScriptRunner runner)
        {
            if (runner == null)
            {
                throw new ArgumentNullException(nameof(runner));
            }

            Unbind();
            _runner = runner;
            _runner.LineShown += OnLineShown;
            _runner.ChoicesShown += OnChoicesShown;
            _runner.Finished += OnFinished;
            Show(runner);
        }

        public void Unbind()
        {
            if (_runner != null)
            {
                _runner.LineShown -= OnLineShown;
                _runner.ChoicesShown -= OnChoicesShown;
                _runner.Finished -= OnFinished;
                _runner = null;
            }

            Flow.Clear();
            _shown = false;
            Refresh();
        }

        // 決定やクリックから呼ぶ。文字送りの途中なら全文を見せ、見せ終えていれば台詞を送る。
        public MessagePress Press()
        {
            var press = Flow.Press();
            if (press == MessagePress.Advance)
            {
                AdvanceRunner();
            }

            Refresh();
            return press;
        }

        // 文字送り・オート・スキップ・演出の待ちを seconds だけ進める。Update は deltaTime で呼び、
        // ストーリーが遅くした時間の分を StoryCutsceneDirector が実時間で足すときにも、同じ送り方になるようここを呼ぶ。
        public void Tick(float seconds)
        {
            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            var runner = _runner;
            if (runner == null)
            {
                return;
            }

            if (runner.State == StoryRunnerState.Waiting)
            {
                // スキップ中は演出の待ちも飛ばす。
                runner.Tick(Flow.IsSkipping ? runner.WaitRemaining : seconds);
            }

            // 台詞でないとき (待ち・選択肢・カメラの命令) に MessageFlow を進めると、オートやスキップが送り先の無いまま台詞を手放すので、台詞の間だけ進める。
            if (runner.State == StoryRunnerState.Line && Flow.Tick(seconds))
            {
                AdvanceRunner();
            }

            Refresh();
        }

        private void Update()
        {
            // 一時停止で Time.timeScale を 0 にしたら文字送りもオートも止まるよう、deltaTime で進める。
            Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (_runner != null)
            {
                _runner.LineShown -= OnLineShown;
                _runner.ChoicesShown -= OnChoicesShown;
                _runner.Finished -= OnFinished;
                _runner = null;
            }

            if (_flow != null)
            {
                _flow.SkipStopped -= OnSkipStopped;
            }
        }

        private void AdvanceRunner()
        {
            if (_runner != null && _runner.State == StoryRunnerState.Line)
            {
                _runner.Advance();
            }
        }

        private void Show(StoryScriptRunner runner)
        {
            if (runner != null && runner.State == StoryRunnerState.Line)
            {
                OnLineShown(runner.Line);
            }
            else
            {
                Refresh();
            }
        }

        private void OnLineShown(StoryLine line)
        {
            _speaker = SpeakerOf(line);
            _body = RubyText.Parse(_text.Get(line.LineKey));
            _viewLength = -1;
            Flow.Show(_runner.Script.Id, _runner.Index, line, _body.Body);
            _shown = true;
            RaiseLineStarted(line);
            Refresh();
        }

        // 選択肢は問いの台詞を読みながら選べるよう、窓を閉じずに送り待ちの印だけを消す。読み飛ばしたまま選ばないよう、スキップもここで止める。
        private void OnChoicesShown(IReadOnlyList<StoryOption> options)
        {
            Flow.Clear();
            Flow.StopSkipping();
            Refresh();
        }

        private void OnFinished()
        {
            // 先に Finished を受けた購読先が窓を別のスクリプトへつなぎ替えていても、配り始めた後の購読の外しは効かずにここへ来る。
            // つなぎ替えた先の台詞を消さないよう、今つないでいるスクリプトが終えたときだけ閉じる。
            if (_runner == null || !_runner.IsFinished)
            {
                return;
            }

            Flow.Clear();
            Flow.StopSkipping();
            _shown = false;
            Refresh();
        }

        private void OnSkipStopped()
        {
            Debug.Log($"{LogTag} skipping stopped", this);
        }

        private void Refresh()
        {
            var view = View;
            if (_runner == null || !_shown)
            {
                if (_viewVisible)
                {
                    view.Hide();
                    _viewVisible = false;
                    _viewLength = -1;
                }

                return;
            }

            var length = Flow.HasLine ? Math.Min(Flow.Typewriter.VisibleLength, _body.Body.Length) : _body.Body.Length;
            var waiting = Flow.IsWaitingForAdvance;
            if (_viewVisible && length == _viewLength && waiting == _viewWaiting)
            {
                return;
            }

            _viewVisible = true;
            _viewLength = length;
            _viewWaiting = waiting;
            view.ShowRuby(_speaker, _body.Prefix(length), waiting);
        }

        private RubyText SpeakerOf(StoryLine line)
        {
            return line.SpeakerKey.Length == 0 ? RubyText.Empty : RubyText.Parse(_text.Get(line.SpeakerKey));
        }

        private void RaiseLineStarted(StoryLine line)
        {
            if (LineStarted == null)
            {
                return;
            }

            // 1 つの購読先が投げても、ほかの購読先 (表情を替える・声を鳴らす) と文字送りを止めない。
            foreach (var handler in LineStarted.GetInvocationList())
            {
                try
                {
                    ((Action<StoryLine>)handler)(line);
                }
                catch (Exception e)
                {
                    Debug.LogError($"{LogTag} a {nameof(LineStarted)} handler threw: {e.Message}", this);
                    Debug.LogException(e, this);
                }
            }
        }

        private MessageWindowView CreateStandIn()
        {
            var standIn = new GameObject(StandInName);
            standIn.transform.SetParent(transform, false);
            return standIn.AddComponent<StandInMessageWindowView>();
        }

        private MessageSpec LoadSpec()
        {
            var source = TuningAssets.Read(_tuning.Asset, MessageJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }
    }
}
