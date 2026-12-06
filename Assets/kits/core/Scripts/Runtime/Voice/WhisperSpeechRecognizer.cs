using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace GameKit.Runtime
{
    // whisper.cpp で声を文字にする認識器。ライブラリとモデルは make whisper (Tools~/whisper.sh) で置く。
    // 無いときや読めないときは IsAvailable を false にして理由を持ち、声の入力を止めるだけでゲームは続ける。
    // モデルは始めに 1 度だけ別のスレッドで読み、認識はそれを待ってから 1 つずつ行う。
    [DisallowMultipleComponent]
    public sealed class WhisperSpeechRecognizer : MonoBehaviour, ISpeechRecognizer
    {
        // whisper.cpp は 1 秒に満たない音を短すぎるとして何も返さないので、短い命令には後ろに無音を足して渡す。
        internal const int MinimumSamples = VoiceUtterance.SampleRate + VoiceUtterance.SampleRate / 10;

        private const int _defaultMaxThreads = 4;

        [SerializeField, Tooltip("ライブラリとモデルの置き場所・聞く言語・スレッドの数などの JSON。空なら Resources/" + WhisperJson.ResourcePath + " から読み、それも無ければキットの既定値を使う")]
        private AssetOverride<TextAsset> _tuning;

        private readonly object _gate = new object();
        private readonly object _abortGate = new object();

        private WhisperSpec _spec;
        private WhisperNative _native;
        private int[] _languageIds;
        private Task<IntPtr> _loading;
        private IntPtr _context;
        private IntPtr _abortFlag;
        private volatile string _failure;
        private volatile bool _destroyed;
        private bool _prepared;

        public WhisperSpec Spec => _spec ??= LoadSpec();

        public bool IsAvailable
        {
            get
            {
                Prepare();
                return _failure == null;
            }
        }

        public string UnavailableReason
        {
            get
            {
                Prepare();
                return _failure;
            }
        }

        // 見つけたライブラリとモデルのパス。探す前と見つからなかったときは null。
        public string LibraryPath { get; private set; }

        public string ModelPath { get; private set; }

        public bool IsModelLoaded
        {
            get
            {
                lock (_gate)
                {
                    return _context != IntPtr.Zero;
                }
            }
        }

        public static WhisperSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                return WhisperSpec.Default;
            }

            try
            {
                return WhisperJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 誤りで声の入力を止めず、既定値で続けて誤りの場所をログに残す。
                Debug.LogError($"{VoiceCommandLog.Tag} {e.Message}; using the built-in defaults");
                return WhisperSpec.Default;
            }
        }

        internal static float[] Padded(float[] samples)
        {
            if (samples == null)
            {
                throw new ArgumentNullException(nameof(samples));
            }

            if (samples.Length >= MinimumSamples)
            {
                return samples;
            }

            var padded = new float[MinimumSamples];
            Array.Copy(samples, padded, samples.Length);
            return padded;
        }

        // whisper は無音や雑音に [BLANK_AUDIO]・(音楽) のような印を返すので、話した言葉として文法に渡さない。
        internal static bool IsNonSpeech(string segment)
        {
            if (string.IsNullOrEmpty(segment))
            {
                return true;
            }

            if (segment.Length < 2)
            {
                return false;
            }

            var first = segment[0];
            var last = segment[segment.Length - 1];
            return (first == '[' && last == ']') || (first == '(' && last == ')') || (first == '（' && last == '）');
        }

        // ライブラリとモデルを探し始める前に、調整値を替える。
        public void Use(WhisperSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (_prepared)
            {
                throw new InvalidOperationException(nameof(Use) + " must be called before the recognizer looks for whisper (" + nameof(IsAvailable) + ", "
                    + nameof(RecognizeAsync) + " or Awake)");
            }

            _spec = spec;
        }

        public async Task<SpeechRecognition> RecognizeAsync(VoiceUtterance utterance, GameLanguage language, CancellationToken cancellationToken)
        {
            if (utterance == null)
            {
                throw new ArgumentNullException(nameof(utterance));
            }

            Prepare();
            if (_failure != null)
            {
                return SpeechRecognition.Failed(_failure, language);
            }

            var spec = Spec;
            string code = null;
            if (!spec.DetectLanguage)
            {
                if (!spec.Accepts(language))
                {
                    return SpeechRecognition.Failed(
                        "whisper does not listen for language " + language + " (" + WhisperJson.LanguagesItem + ": " + string.Join(", ", spec.Languages) + ")",
                        language);
                }

                code = language.Code;
            }

            var request = new Request
            {
                Native = _native,
                Spec = spec,
                Samples = Padded(utterance.Samples),
                AudioSeconds = utterance.Seconds,
                Code = code,
                LanguageIds = _languageIds,
                Threads = spec.Threads > 0 ? spec.Threads : Math.Max(1, Math.Min(_defaultMaxThreads, Environment.ProcessorCount)),
                Asked = language,
            };
            await _loading.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return await Task.Run(() => Transcribe(request, cancellationToken), cancellationToken).ConfigureAwait(false);
        }

        private void Awake()
        {
            Prepare();
        }

        private void OnDestroy()
        {
            _destroyed = true;
            Abort();
            var loading = _loading;
            if (loading == null)
            {
                Release();
                return;
            }

            // 読み込み中や認識中のモデルを放すと whisper が落ちるので、終わるのを待ってから別のスレッドで放す。
            loading.ContinueWith(_ => Release(), TaskScheduler.Default);
        }

        private void Prepare()
        {
            if (_prepared)
            {
                return;
            }

            _prepared = true;
            var platform = WhisperPaths.Current;
            if (platform == WhisperPlatform.Unsupported)
            {
                _failure = "whisper.cpp has no library for " + Application.platform;
                return;
            }

            var spec = Spec;
            var candidates = WhisperPaths.LibraryCandidates(spec, platform, Application.dataPath, Application.isEditor);
            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    LibraryPath = candidate;
                    break;
                }
            }

            if (LibraryPath == null)
            {
                _failure = "no whisper library at " + string.Join(" or ", candidates) + "; run make whisper (Tools~/whisper.sh) to build it";
                return;
            }

            var modelPath = WhisperPaths.ModelPath(spec, Application.streamingAssetsPath);
            if (!File.Exists(modelPath))
            {
                _failure = "no whisper model at " + modelPath + "; run make whisper (Tools~/whisper.sh) to download it";
                return;
            }

            ModelPath = modelPath;
            var clock = Stopwatch.StartNew();
            var native = WhisperNative.Load(LibraryPath, platform, out var failure);
            if (native == null)
            {
                _failure = failure;
                return;
            }

            Debug.Log(VoiceCommandLog.WhisperLibraryLoaded(LibraryPath, native.SystemInfo(), clock.Elapsed.TotalSeconds), this);
            var ids = new int[spec.Languages.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = native.LanguageId(spec.Languages[i]);
                if (ids[i] < 0)
                {
                    _failure = "whisper does not know the language '" + spec.Languages[i] + "' in " + WhisperJson.LanguagesItem;
                    return;
                }
            }

            _native = native;
            _languageIds = ids;
            _abortFlag = Marshal.AllocHGlobal(sizeof(int));
            Marshal.WriteInt32(_abortFlag, 0);
            var useGpu = spec.UseGpu;
            _loading = Task.Run(() => LoadModel(native, modelPath, useGpu));
        }

        // 別のスレッドで走るので、ログに this を渡さない。
        private IntPtr LoadModel(WhisperNative native, string path, bool useGpu)
        {
            var clock = Stopwatch.StartNew();
            IntPtr context;
            try
            {
                context = native.Init(path, useGpu);
            }
            catch (Exception e)
            {
                return ModelFailed("reading " + path + " threw " + e.GetType().Name + ": " + e.Message);
            }

            if (context == IntPtr.Zero)
            {
                return ModelFailed("whisper could not read " + path + " (whisper's own message is in the Editor or Player log)");
            }

            lock (_gate)
            {
                if (_destroyed)
                {
                    native.Free(context);
                    return IntPtr.Zero;
                }

                _context = context;
            }

            Debug.Log(VoiceCommandLog.WhisperModelLoaded(path, clock.Elapsed.TotalSeconds));
            return context;
        }

        private IntPtr ModelFailed(string reason)
        {
            _failure = reason;
            Debug.LogWarning(VoiceCommandLog.WhisperModelFailed(reason));
            return IntPtr.Zero;
        }

        private SpeechRecognition Transcribe(Request request, CancellationToken cancellationToken)
        {
            lock (_gate)
            {
                var context = _context;
                if (_destroyed || context == IntPtr.Zero)
                {
                    return SpeechRecognition.Failed(_failure ?? "the whisper model is not loaded", request.Asked);
                }

                cancellationToken.ThrowIfCancellationRequested();
                var clock = Stopwatch.StartNew();
                var code = request.Code;
                var detected = code == null;
                if (detected)
                {
                    var id = request.Native.Detect(context, request.Samples, request.Threads, request.LanguageIds);
                    code = id < 0 ? null : request.Native.LanguageCode(id);
                    if (code == null || !GameLanguage.IsValidCode(code))
                    {
                        return SpeechRecognition.Failed("whisper could not tell the language among " + string.Join(", ", request.Spec.Languages), request.Asked);
                    }
                }

                var language = new GameLanguage(code);
                int status;
                lock (_abortGate)
                {
                    Marshal.WriteInt32(_abortFlag, 0);
                }

                using (cancellationToken.Register(Abort))
                {
                    status = request.Native.Transcribe(context, request.Samples, code, request.Threads, request.Spec.PromptFor(language), _abortFlag);
                }

                cancellationToken.ThrowIfCancellationRequested();
                if (status != 0)
                {
                    return SpeechRecognition.Failed(_destroyed ? "the recognizer was destroyed" : "whisper_full returned " + status, request.Asked);
                }

                var text = new StringBuilder();
                var count = request.Native.SegmentCount(context);
                for (var i = 0; i < count; i++)
                {
                    var segment = request.Native.SegmentText(context, i).Trim();
                    if (IsNonSpeech(segment))
                    {
                        continue;
                    }

                    if (text.Length > 0)
                    {
                        text.Append(' ');
                    }

                    text.Append(segment);
                }

                Debug.Log(VoiceCommandLog.WhisperTranscribed(request.AudioSeconds, code, detected, request.Threads, clock.Elapsed.TotalSeconds));
                return SpeechRecognition.Recognized(text.ToString(), language);
            }
        }

        private void Abort()
        {
            lock (_abortGate)
            {
                if (_abortFlag != IntPtr.Zero)
                {
                    Marshal.WriteInt32(_abortFlag, 1);
                }
            }
        }

        private void Release()
        {
            lock (_gate)
            {
                if (_context != IntPtr.Zero)
                {
                    _native.Free(_context);
                    _context = IntPtr.Zero;
                }
            }

            lock (_abortGate)
            {
                if (_abortFlag != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(_abortFlag);
                    _abortFlag = IntPtr.Zero;
                }
            }
        }

        private WhisperSpec LoadSpec()
        {
            var tuning = _tuning.Resolve(() => Resources.Load<TextAsset>(WhisperJson.ResourcePath));
            return ReadSpec(tuning != null ? tuning.text : null, tuning != null ? tuning.name : WhisperJson.ResourcePath);
        }

        private sealed class Request
        {
            public WhisperNative Native;
            public WhisperSpec Spec;
            public float[] Samples;
            public float AudioSeconds;
            public string Code;
            public int[] LanguageIds;
            public int Threads;
            public GameLanguage Asked;
        }
    }
}
