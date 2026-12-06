using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Runtime
{
    public static class WhisperJson
    {
        public const string ResourcePath = "Tuning/voice-whisper";

        public const string LibraryFolderItem = "libraryFolder";
        public const string LibraryItem = "library";
        public const string ModelFolderItem = "modelFolder";
        public const string ModelItem = "model";
        public const string LanguagesItem = "languages";
        public const string DetectLanguageItem = "detectLanguage";
        public const string ThreadsItem = "threads";
        public const string UseGpuItem = "useGpu";
        public const string PromptsItem = "prompts";
        public const string PromptLanguageItem = "language";
        public const string PromptTextItem = "text";

        private const string _kind = "whisper JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            LibraryFolderItem, LibraryItem, ModelFolderItem, ModelItem, LanguagesItem, DetectLanguageItem, ThreadsItem, UseGpuItem, PromptsItem,
        };

        public static IReadOnlyList<string> PromptItemNames { get; } = new[] { PromptLanguageItem, PromptTextItem };

        public static WhisperSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var libraryFolder = fields.ReadString(LibraryFolderItem, WhisperSpec.DefaultLibraryFolder);
                var library = fields.ReadString(LibraryItem, WhisperSpec.DefaultLibrary);
                var modelFolder = fields.ReadString(ModelFolderItem, WhisperSpec.DefaultModelFolder);
                var model = fields.ReadString(ModelItem, WhisperSpec.DefaultModel);
                var languages = SpecJsonReader.ReadStrings(fields, LanguagesItem);
                var detectLanguage = fields.ReadBool(DetectLanguageItem, WhisperSpec.DefaultDetectLanguage);
                var threads = fields.ReadInt(ThreadsItem, WhisperSpec.DefaultThreads);
                var useGpu = fields.ReadBool(UseGpuItem, WhisperSpec.DefaultUseGpu);
                var prompts = SpecJsonReader.ReadList(
                    fields,
                    PromptsItem,
                    PromptItemNames,
                    entry => new WhisperPrompt(SpecJsonReader.RequireText(entry, PromptLanguageItem), SpecJsonReader.RequireText(entry, PromptTextItem)));
                return SpecJsonReader.Build(
                    fields,
                    ItemNames,
                    () => new WhisperSpec(libraryFolder, library, modelFolder, model, languages, detectLanguage, threads, useGpu, prompts));
            });
        }
    }
}
