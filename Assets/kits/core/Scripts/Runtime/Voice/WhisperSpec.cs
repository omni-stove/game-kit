using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using GameKit.Core;

namespace GameKit.Runtime
{
    // whisper.cpp の認識器の調整値。ライブラリとモデルの置き場所、聞く言語、計算のしかたを持つ。
    public sealed class WhisperSpec
    {
        public const string DefaultLibraryFolder = "Plugins/Whisper";
        public const string DefaultLibrary = "gamekit_whisper";
        public const string DefaultModelFolder = "Whisper";
        public const string DefaultModel = "ggml-small.bin";
        public const bool DefaultDetectLanguage = false;
        public const int DefaultThreads = 0;
        public const int MaxThreads = 64;
        public const bool DefaultUseGpu = true;

        private static readonly string[] _defaultLanguages = { "ja", "en" };

        public static IReadOnlyList<string> DefaultLanguages { get; } = new ReadOnlyCollection<string>(_defaultLanguages);

        public static readonly WhisperSpec Default = new WhisperSpec();

        public WhisperSpec(
            string libraryFolder = DefaultLibraryFolder,
            string library = DefaultLibrary,
            string modelFolder = DefaultModelFolder,
            string model = DefaultModel,
            IReadOnlyList<string> languages = null,
            bool detectLanguage = DefaultDetectLanguage,
            int threads = DefaultThreads,
            bool useGpu = DefaultUseGpu,
            IReadOnlyList<WhisperPrompt> prompts = null)
        {
            LibraryFolder = Folder(libraryFolder, nameof(libraryFolder));
            Library = FileName(library, nameof(library));
            ModelFolder = Folder(modelFolder, nameof(modelFolder));
            Model = FileName(model, nameof(model));
            Languages = ReadLanguages(languages ?? DefaultLanguages, nameof(languages));
            DetectLanguage = detectLanguage;
            if (threads < 0 || threads > MaxThreads)
            {
                throw new ArgumentOutOfRangeException(nameof(threads), threads, nameof(threads) + " must be 0 (as many as fit) to " + MaxThreads);
            }

            Threads = threads;
            UseGpu = useGpu;
            Prompts = ReadPrompts(prompts ?? Array.Empty<WhisperPrompt>(), Languages, nameof(prompts));
        }

        // ライブラリを探すフォルダー。Editor では Assets からの相対で、この下の OS の名前 (macOS・Linux・Windows) のフォルダーを見る。
        // 絶対パスならそのまま使う。ビルドしたゲームでは、Unity がプラグインを集めるフォルダーも探す。
        public string LibraryFolder { get; }

        // OS ごとの前後 (lib・.so・.dylib・.dll) を付けない、ライブラリの名前。
        public string Library { get; }

        // モデルを探すフォルダー。StreamingAssets からの相対か、絶対パス。
        public string ModelFolder { get; }

        public string Model { get; }

        // 聞く言語。DetectLanguage でなければ、設定の言語がこの中にあるときだけ認識する。
        public IReadOnlyList<string> Languages { get; }

        // 設定の言語を使わず、Languages の中から whisper に聞き分けさせる。
        public bool DetectLanguage { get; }

        // 認識に使うスレッドの数。0 なら CPU の数に合わせて 4 まで使う。
        public int Threads { get; }

        public bool UseGpu { get; }

        // 言語ごとに認識の前に渡す文。班や目印の名前を書いておくと、その言い方で聞き取りやすくなる。
        public IReadOnlyList<WhisperPrompt> Prompts { get; }

        public bool Accepts(GameLanguage language)
        {
            if (!language.IsDefined)
            {
                return false;
            }

            foreach (var code in Languages)
            {
                if (string.Equals(code, language.Code, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // 無ければ null。
        public string PromptFor(GameLanguage language)
        {
            if (!language.IsDefined)
            {
                return null;
            }

            foreach (var prompt in Prompts)
            {
                if (string.Equals(prompt.Language, language.Code, StringComparison.OrdinalIgnoreCase))
                {
                    return prompt.Text;
                }
            }

            return null;
        }

        private static string Folder(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(name + " must not be empty", name);
            }

            if (value.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                throw new ArgumentException(name + " '" + value + "' has a character a path cannot hold", name);
            }

            return value.Trim();
        }

        private static string FileName(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(name + " must not be empty", name);
            }

            var trimmed = value.Trim();
            if (trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || trimmed.IndexOf('/') >= 0 || trimmed.IndexOf('\\') >= 0)
            {
                throw new ArgumentException(name + " '" + value + "' must be a file name, not a path", name);
            }

            return trimmed;
        }

        private static IReadOnlyList<string> ReadLanguages(IReadOnlyList<string> languages, string name)
        {
            if (languages.Count == 0)
            {
                throw new ArgumentException(name + " must list at least one language", name);
            }

            var list = new List<string>(languages.Count);
            foreach (var language in languages)
            {
                var code = language?.Trim() ?? string.Empty;
                if (!GameLanguage.IsValidCode(code))
                {
                    throw new ArgumentException(name + ": '" + language + "' is not a language code", name);
                }

                foreach (var seen in list)
                {
                    if (string.Equals(seen, code, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ArgumentException(name + ": '" + code + "' is listed twice", name);
                    }
                }

                list.Add(code);
            }

            return new ReadOnlyCollection<string>(list);
        }

        private static IReadOnlyList<WhisperPrompt> ReadPrompts(IReadOnlyList<WhisperPrompt> prompts, IReadOnlyList<string> languages, string name)
        {
            var list = new List<WhisperPrompt>(prompts.Count);
            foreach (var prompt in prompts)
            {
                if (prompt == null)
                {
                    throw new ArgumentException(name + " must not hold null", name);
                }

                var listed = false;
                foreach (var code in languages)
                {
                    listed |= string.Equals(code, prompt.Language, StringComparison.OrdinalIgnoreCase);
                }

                if (!listed)
                {
                    throw new ArgumentException(name + ": '" + prompt.Language + "' is not one of the languages", name);
                }

                foreach (var seen in list)
                {
                    if (string.Equals(seen.Language, prompt.Language, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ArgumentException(name + ": '" + prompt.Language + "' has two prompts", name);
                    }
                }

                list.Add(prompt);
            }

            return new ReadOnlyCollection<WhisperPrompt>(list);
        }
    }
}
