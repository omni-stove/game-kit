using System;
using System.Collections.Generic;
using System.Threading;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // マイクの取り込みから命令までをつなぐ。取り込み → 認識 → 文法の照合 → (決まらなければ) LLM の順に進め、決まった命令を CommandIssued で出す。
    // 命令をどう動かすかはゲームが CommandIssued で受けて決める。
    [DisallowMultipleComponent]
    public sealed class VoiceCommandInput : MonoBehaviour
    {
        [SerializeField, Tooltip("取り込みの閾値・無音の秒・最長の秒などの JSON。空なら Resources/" + VoiceCaptureJson.ResourcePath + " から読み、それも無ければキットの既定値を使う")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("押して話すキーの Input Action。空なら調整値の pushToTalkBinding の割り当てを使う")]
        private InputActionReference _pushToTalk;

        [SerializeField, Tooltip("ISpeechRecognizer を実装した部品。空なら同じ GameObject から探す")]
        private MonoBehaviour _recognizer;

        [SerializeField, Tooltip("文法の JSON。言語は JSON の language で決まり、その言語では Resources/Voice/<言語コード>/grammar の代わりに使う")]
        private TextAsset[] _grammarAssets = Array.Empty<TextAsset>();

        [SerializeField, Tooltip("文法で決まらなかった文を回す LLM の中継の JSON (enabled・endpoint・timeoutSeconds)。空なら Resources/" + VoiceLlmRelayJson.ResourcePath + " から読み、それも無ければ中継を使わない")]
        private AssetOverride<TextAsset> _llmRelay;

        private readonly Queue<VoiceUtterance> _queue = new Queue<VoiceUtterance>();
        private readonly List<float> _captured = new List<float>();
        private readonly Dictionary<string, VoiceGrammar> _grammars = new Dictionary<string, VoiceGrammar>(StringComparer.Ordinal);
        private readonly Dictionary<string, VoiceGrammar> _usedGrammars = new Dictionary<string, VoiceGrammar>(StringComparer.Ordinal);

        private VoiceCaptureSpec _spec;
        private VoiceSegmenter _segmenter;
        private VoiceCommandPipeline _pipeline;
        private VoiceCommandSettingsStore _store;
        private VoiceCommandSettings _settings;
        private VoiceMicrophone _microphone;
        private ISpeechRecognizer _recognizerOverride;
        private VoiceLlmRelaySpec _llmRelaySpec;
        private HttpVoiceIntentLlm _ownLlm;
        private bool _llmChosen;
        private GameLanguage? _gameLanguage;
        private CancellationTokenSource _cancel;
        private InputAction _ownAction;
        private InputAction _enabledByUs;
        private bool _uiHeld;
        private bool _wasHeld;
        private bool _running;
        private bool _askedPermission;
        private bool _readGrammarAssets;
        private double _silenceCarry;

        // 文法か LLM で決まった命令。
        public event Action<VoiceMatch> CommandIssued;

        // 区切りごとに、決まったかどうかと各段の時間。聞き返しや画面の表示に使う。
        public event Action<VoiceCommandResult> Processed;

        // 区切りを切り出し始めた。話している印を出すのに使う。
        public event Action CaptureStarted;

        public VoiceCaptureSpec Spec => _spec ??= LoadSpec();

        public VoiceCommandSettings Settings => _settings ??= Store.Load();

        public VoiceCommandSettingsStore Store
        {
            get => _store ??= new VoiceCommandSettingsStore();
            set => _store = value ?? throw new ArgumentNullException(nameof(value));
        }

        public ISpeechRecognizer Recognizer
        {
            get
            {
                if (_recognizerOverride != null)
                {
                    return _recognizerOverride;
                }

                if (_recognizer is ISpeechRecognizer serialized)
                {
                    return serialized;
                }

                return GetComponent<ISpeechRecognizer>();
            }

            set => _recognizerOverride = value;
        }

        // 渡すと、調整値の中継の代わりにこれを使う。null を渡すと LLM に回さない。
        public IVoiceIntentLlm Llm
        {
            get => Pipeline.Llm;
            set
            {
                if (_ownLlm != null && !ReferenceEquals(value, _ownLlm))
                {
                    _ownLlm.Dispose();
                    _ownLlm = null;
                }

                _llmChosen = true;
                Pipeline.Llm = value;
            }
        }

        public VoiceLlmRelaySpec LlmRelaySpec => _llmRelaySpec ??= LoadLlmRelaySpec();

        // 班の名前や目印など、枠の候補。ゲームが実行中に種類ごとに入れ替える。
        public VoiceCandidates Candidates
        {
            get => Pipeline.Candidates;
            set => Pipeline.Candidates = value;
        }

        // 声の設定が言語を決めていないときに使う言語。ゲームが渡さなければ、保存したゲームの言語を読む。
        public GameLanguage GameLanguage
        {
            get => _gameLanguage ??= new LanguagePreferenceStore().Load();
            set
            {
                if (!value.IsDefined)
                {
                    throw new ArgumentException(nameof(value) + " must be a defined language", nameof(value));
                }

                _gameLanguage = value;
            }
        }

        public GameLanguage Language => Settings.LanguageOr(GameLanguage);

        public bool IsCapturing => _segmenter != null && _segmenter.IsCapturing;

        public bool IsBusy => _running || _queue.Count > 0;

        // 話している間に次の区切りが認識を待つこともあるので、聞いている方を先に見る。
        public VoiceListening Listening => IsCapturing ? VoiceListening.Listening : IsBusy ? VoiceListening.Recognizing : VoiceListening.Idle;

        public string PushToTalkKeyText => InputControlPath.ToHumanReadableString(Spec.PushToTalkBinding, InputControlPath.HumanReadableStringOptions.OmitDevice);

        public bool HasMicrophone => _microphone != null && _microphone.IsOpen;

        public string MicrophoneFailure => _microphone?.Failure;

        private VoiceCommandPipeline Pipeline => _pipeline ??= new VoiceCommandPipeline(GrammarFor);

        private VoiceSegmenter Segmenter
        {
            get
            {
                if (_segmenter == null)
                {
                    _segmenter = new VoiceSegmenter(Spec, Settings.Mode);
                    _segmenter.Started += OnCaptureStarted;
                    _segmenter.Ended += Submit;
                    _segmenter.Discarded += OnDiscarded;
                }

                return _segmenter;
            }
        }

        public static VoiceCaptureSpec ReadSpec(string text, string sourceName)
        {
            // 誤りで声の入力を止めず、既定値で続けて誤りの場所をログに残す。
            return TuningAssets.ReadOr(
                text, sourceName, VoiceCaptureJson.Parse, VoiceCaptureSpec.Default, message => Debug.LogError($"{VoiceCommandLog.Tag} {message}; using the built-in defaults"));
        }

        public static VoiceLlmRelaySpec ReadLlmRelaySpec(string text, string sourceName)
        {
            // 誤った送り先に声の文を送らないよう、読めなければ中継を使わずに続ける。
            return TuningAssets.ReadOr(
                text, sourceName, VoiceLlmRelayJson.Parse, VoiceLlmRelaySpec.Default, message => Debug.LogError(VoiceCommandLog.LlmRelayInvalid(sourceName, message)));
        }

        // LLM の中継の送り方を替える。使わない設定なら LLM に回さない。
        public void UseLlmRelay(VoiceLlmRelaySpec spec)
        {
            _llmRelaySpec = spec ?? throw new ArgumentNullException(nameof(spec));
            var relay = spec.Enabled ? new HttpVoiceIntentLlm(spec) : null;
            Llm = relay;
            _ownLlm = relay;
            Debug.Log(VoiceCommandLog.LlmRelay(spec), this);
        }

        // 取り込みの調整値を替える。話している途中の区切りは捨てる。
        public void Use(VoiceCaptureSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            DropSegmenter();
            if (isActiveAndEnabled)
            {
                BindPushToTalk();
            }
        }

        // Resources の文法の代わりに、その言語ではこの文法を使う。
        public void UseGrammar(VoiceGrammar grammar)
        {
            if (grammar == null)
            {
                throw new ArgumentNullException(nameof(grammar));
            }

            _usedGrammars[grammar.Language.Code] = grammar;
        }

        // 保存はしない。保存は VoiceCommandSettingsStore.Save でし、保存すると有効な部品すべてに届く。
        public void ApplySettings(VoiceCommandSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var previous = _settings;
            _settings = settings;
            if (_segmenter != null)
            {
                _segmenter.Mode = settings.Mode;
            }

            // 方式もマイクも変わらないときに戻すと、区切り側の押している状態と食い違い、離しても Release が呼ばれなくなる。
            var microphoneChanged = previous != null && !string.Equals(previous.Microphone, settings.Microphone, StringComparison.Ordinal);
            if (previous == null || previous.Mode != settings.Mode || microphoneChanged)
            {
                _wasHeld = false;
            }

            if (microphoneChanged && isActiveAndEnabled)
            {
                Segmenter.Interrupt();
                OpenMicrophone();
            }
        }

        // 画面のボタンなど、キー以外で押して話すときに呼ぶ。
        public void BeginTalk()
        {
            _uiHeld = true;
        }

        public void EndTalk()
        {
            _uiHeld = false;
        }

        // 切り出した区切りを認識に回す。マイクを通さずに音を渡すときも使う。
        public void Submit(VoiceUtterance utterance)
        {
            if (utterance == null)
            {
                throw new ArgumentNullException(nameof(utterance));
            }

            _queue.Enqueue(utterance);
            while (_queue.Count > Spec.MaxQueued)
            {
                var dropped = _queue.Dequeue();
                Debug.LogWarning(VoiceCommandLog.Dropped(dropped.Seconds, Spec.MaxQueued), this);
            }

            Debug.Log(VoiceCommandLog.Captured(utterance, _queue.Count), this);
            Drain();
        }

        // Edit Mode では Update が走らないので、テストはこれを直に呼ぶ。
        internal void Step(float deltaSeconds, bool keyHeld)
        {
            var segmenter = Segmenter;
            if (Settings.PushToTalk)
            {
                var held = keyHeld || _uiHeld;
                if (held && !_wasHeld)
                {
                    segmenter.Press();
                }
                else if (!held && _wasHeld)
                {
                    segmenter.Release();
                }

                _wasHeld = held;
            }

            _captured.Clear();
            if (_microphone != null && _microphone.IsOpen)
            {
                if (!_microphone.Pump(_captured))
                {
                    segmenter.Interrupt();
                    _wasHeld = false;
                    Debug.LogWarning(VoiceCommandLog.MicrophoneUnavailable(Settings.Microphone, _microphone.Failure), this);
                }
            }
            else
            {
                // マイクが無くても押して話すの区切りを作り、認識から先を確かめられるよう、押していた間の長さの無音を流す。
                _silenceCarry += deltaSeconds * VoiceUtterance.SampleRate;
                var count = (int)Math.Floor(_silenceCarry);
                _silenceCarry -= count;
                for (var i = 0; i < count; i++)
                {
                    _captured.Add(0f);
                }
            }

            segmenter.Push(_captured);
        }

        // 無効の間の Submit が作った取り消しの印を上書きすると、そのとき走っていた区切りを止められなくなるので、先に取り消して放す。
        internal void RenewCancellation()
        {
            _cancel?.Cancel();
            _cancel?.Dispose();
            _cancel = new CancellationTokenSource();
        }

        private void OnEnable()
        {
            RenewCancellation();
            VoiceCommandSettingsStore.Saved += OnSettingsSaved;
            _ = Settings;
            _ = Segmenter;
            BindPushToTalk();
            Debug.Log(VoiceCommandLog.Microphones(VoiceMicrophone.Devices), this);
            OpenMicrophone();
            var recognizer = Recognizer;
            if (recognizer == null)
            {
                Debug.LogWarning(VoiceCommandLog.RecognizerUnavailable("no " + nameof(ISpeechRecognizer) + " is set"), this);
            }
            else if (!recognizer.IsAvailable)
            {
                Debug.LogWarning(VoiceCommandLog.RecognizerUnavailable(recognizer.UnavailableReason), this);
            }

            // ゲームが Llm を渡していれば、調整値の中継で上書きしない。
            if (!_llmChosen)
            {
                UseLlmRelay(LlmRelaySpec);
            }
        }

        private void OnDisable()
        {
            VoiceCommandSettingsStore.Saved -= OnSettingsSaved;
            _cancel?.Cancel();
            _cancel?.Dispose();
            _cancel = null;
            _queue.Clear();
            _segmenter?.Reset();
            _wasHeld = false;
            _uiHeld = false;
            _microphone?.Close();
            UnbindPushToTalk();
        }

        private void OnDestroy()
        {
            _ownAction?.Dispose();
            _ownAction = null;
            _ownLlm?.Dispose();
            _ownLlm = null;
        }

        private void Update()
        {
            Step(Time.unscaledDeltaTime, HeldInput.IsHeld(PushToTalkAction));
        }

        private InputAction PushToTalkAction => _pushToTalk != null && _pushToTalk.action != null ? _pushToTalk.action : _ownAction;

        private void BindPushToTalk()
        {
            UnbindPushToTalk();
            if (_pushToTalk == null || _pushToTalk.action == null)
            {
                _ownAction?.Dispose();
                _ownAction = new InputAction("VoicePushToTalk", InputActionType.Button, Spec.PushToTalkBinding);
            }

            // ゲームが有効にしていない Action は IsHeld が見ないので、ここで有効にし、外すときに有効にした分だけ戻す。
            var action = PushToTalkAction;
            if (action != null && !action.enabled)
            {
                action.Enable();
                _enabledByUs = action;
            }
        }

        private void UnbindPushToTalk()
        {
            if (_enabledByUs != null)
            {
                _enabledByUs.Disable();
                _enabledByUs = null;
            }
        }

        private void OpenMicrophone()
        {
            _microphone ??= new VoiceMicrophone();
            var device = Settings.Microphone;
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone) && !_askedPermission)
            {
                _askedPermission = true;
                AskPermission().LogExceptionsAndForget();
            }

            if (_microphone.Open(device, out var notFound))
            {
                if (notFound)
                {
                    Debug.LogWarning(VoiceCommandLog.MicrophoneNotFound(device), this);
                }

                Debug.Log(VoiceCommandLog.MicrophoneOpened(_microphone.Device, _microphone.SampleRate, _microphone.Channels), this);
                return;
            }

            Debug.LogWarning(VoiceCommandLog.MicrophoneUnavailable(device, _microphone.Failure), this);
        }

        private async Awaitable AskPermission()
        {
            try
            {
                await Awaitable.FromAsyncOperation(Application.RequestUserAuthorization(UserAuthorization.Microphone), destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (isActiveAndEnabled && Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                OpenMicrophone();
            }
        }

        private void OnSettingsSaved(string key, VoiceCommandSettings settings)
        {
            if (string.Equals(key, Store.Key, StringComparison.Ordinal))
            {
                ApplySettings(settings);
            }
        }

        private void OnCaptureStarted()
        {
            CaptureStarted?.Invoke();
        }

        private void OnDiscarded(VoiceCaptureEnd end, float seconds)
        {
            Debug.Log(VoiceCommandLog.Discarded(end, seconds, Spec.MinSeconds), this);
        }

        private void Drain()
        {
            if (_running)
            {
                return;
            }

            DrainAsync().LogExceptionsAndForget();
        }

        private async Awaitable DrainAsync()
        {
            _running = true;
            _cancel ??= new CancellationTokenSource();
            var token = _cancel.Token;
            try
            {
                while (_queue.Count > 0 && !token.IsCancellationRequested)
                {
                    var utterance = _queue.Dequeue();
                    VoiceCommandResult result;
                    try
                    {
                        Pipeline.Recognizer = Recognizer;
                        result = await Pipeline.RunAsync(utterance, Language, token);
                    }
                    catch (Exception e)
                    {
                        // 1 つの区切りで投げても、次の区切りは受ける。
                        Debug.LogException(e, this);
                        continue;
                    }

                    if (result.Outcome != VoiceCommandOutcome.Cancelled)
                    {
                        Publish(result);
                    }
                }
            }
            finally
            {
                _running = false;
            }

            // 止めて有効にし直す間に積まれた区切りは、新しい取り消しの印で続けて回す。
            if (_queue.Count > 0 && _cancel != null && !_cancel.IsCancellationRequested)
            {
                Drain();
            }
        }

        private void Publish(VoiceCommandResult result)
        {
            if (result.IsAccepted)
            {
                Debug.Log(VoiceCommandLog.Command(result), this);
            }
            else
            {
                Debug.Log(VoiceCommandLog.Finished(result), this);
            }

            try
            {
                Processed?.Invoke(result);
                if (result.IsAccepted)
                {
                    CommandIssued?.Invoke(result.Match);
                }
            }
            catch (Exception e)
            {
                // 受け手が投げても、声の入力は止めない。
                Debug.LogError(VoiceCommandLog.HandlerFailed(e.Message), this);
                Debug.LogException(e, this);
            }
        }

        private VoiceGrammar GrammarFor(GameLanguage language)
        {
            ReadGrammarAssets();
            if (_usedGrammars.TryGetValue(language.Code, out var used))
            {
                return used;
            }

            if (_grammars.TryGetValue(language.Code, out var cached))
            {
                return cached;
            }

            var path = VoiceGrammarJson.ResourcePath(language);
            var source = TuningAssets.Read(null, path);
            var grammar = TuningAssets.ReadOr<VoiceGrammar>(
                source.Text, source.Name, VoiceGrammarJson.Parse, null, message => Debug.LogError(VoiceCommandLog.GrammarInvalid(path, message), this));

            // 無い・壊れた文法を区切りごとに読み直さないよう、無いことも覚える。
            _grammars[language.Code] = grammar;
            return grammar;
        }

        // UseGrammar で渡した文法を上書きしないよう、欄の文法はその言語に何も無いときだけ入れる。
        private void ReadGrammarAssets()
        {
            if (_readGrammarAssets)
            {
                return;
            }

            _readGrammarAssets = true;
            foreach (var asset in _grammarAssets ?? Array.Empty<TextAsset>())
            {
                if (asset == null)
                {
                    continue;
                }

                var name = asset.name;
                var grammar = TuningAssets.ReadOr<VoiceGrammar>(
                    asset.text, name, VoiceGrammarJson.Parse, null, message => Debug.LogError(VoiceCommandLog.GrammarInvalid(name, message), this));
                if (grammar != null && !_usedGrammars.ContainsKey(grammar.Language.Code))
                {
                    _usedGrammars.Add(grammar.Language.Code, grammar);
                }
            }
        }

        private void DropSegmenter()
        {
            if (_segmenter == null)
            {
                return;
            }

            _segmenter.Started -= OnCaptureStarted;
            _segmenter.Ended -= Submit;
            _segmenter.Discarded -= OnDiscarded;
            _segmenter = null;
            _wasHeld = false;
        }

        private VoiceCaptureSpec LoadSpec()
        {
            var source = TuningAssets.Read(_tuning.Asset, VoiceCaptureJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }

        private VoiceLlmRelaySpec LoadLlmRelaySpec()
        {
            var source = TuningAssets.Read(_llmRelay.Asset, VoiceLlmRelayJson.ResourcePath);
            return ReadLlmRelaySpec(source.Text, source.Name);
        }
    }
}
