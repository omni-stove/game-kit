using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace GameKit.Runtime
{
    // Tools~/whisper/gamekit_whisper.c が出す関数。
    // 置き場所をデータで替えられるよう、[DllImport] の決まった名前で探させず、パスを指して開いて関数を引く。
    internal sealed class WhisperNative
    {
        // gamekit_whisper.c の GKW_ABI と合わせる。
        public const int Abi = 1;

        private WhisperNative()
        {
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int AbiFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr TextFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr InitFn(byte[] modelPath, int useGpu);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FreeFn(IntPtr context);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int LangIdFn(byte[] code);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr LangStrFn(int id);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DetectFn(IntPtr context, float[] samples, int count, int threads, int[] languageIds, int languageCount);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int TranscribeFn(IntPtr context, float[] samples, int count, byte[] language, int threads, byte[] prompt, IntPtr abortFlag);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int ContextIntFn(IntPtr context);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr SegmentTextFn(IntPtr context, int index);

        private TextFn _systemInfo;
        private InitFn _init;
        private FreeFn _free;
        private LangIdFn _langId;
        private LangStrFn _langStr;
        private DetectFn _detect;
        private TranscribeFn _transcribe;
        private ContextIntFn _segmentCount;
        private SegmentTextFn _segmentText;

        public string Path { get; private set; }

        // 開けなければ null を返し、failure に理由を入れる。開いたライブラリは閉じない (whisper の作ったスレッドが残ることがあるため)。
        public static WhisperNative Load(string path, WhisperPlatform platform, out string failure)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            var handle = NativeLibraryLoader.Open(path, platform, out failure);
            if (handle == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var abi = Bind<AbiFn>(handle, platform, "gkw_abi")();
                if (abi != Abi)
                {
                    failure = path + " is built for interface " + abi + ", but this kit needs " + Abi + "; run make whisper again";
                    return null;
                }

                var native = new WhisperNative
                {
                    Path = path,
                    _systemInfo = Bind<TextFn>(handle, platform, "gkw_system_info"),
                    _init = Bind<InitFn>(handle, platform, "gkw_init"),
                    _free = Bind<FreeFn>(handle, platform, "gkw_free"),
                    _langId = Bind<LangIdFn>(handle, platform, "gkw_lang_id"),
                    _langStr = Bind<LangStrFn>(handle, platform, "gkw_lang_str"),
                    _detect = Bind<DetectFn>(handle, platform, "gkw_detect"),
                    _transcribe = Bind<TranscribeFn>(handle, platform, "gkw_transcribe"),
                    _segmentCount = Bind<ContextIntFn>(handle, platform, "gkw_segment_count"),
                    _segmentText = Bind<SegmentTextFn>(handle, platform, "gkw_segment_text"),
                };
                failure = null;
                return native;
            }
            catch (EntryPointNotFoundException e)
            {
                failure = path + " is not a gamekit_whisper library: " + e.Message;
                return null;
            }
        }

        public string SystemInfo()
        {
            return Utf8.Read(_systemInfo()) ?? string.Empty;
        }

        public IntPtr Init(string modelPath, bool useGpu)
        {
            return _init(Utf8.Bytes(modelPath), useGpu ? 1 : 0);
        }

        public void Free(IntPtr context)
        {
            _free(context);
        }

        public int LanguageId(string code)
        {
            return _langId(Utf8.Bytes(code));
        }

        public string LanguageCode(int id)
        {
            return Utf8.Read(_langStr(id));
        }

        public int Detect(IntPtr context, float[] samples, int threads, int[] languageIds)
        {
            return _detect(context, samples, samples.Length, threads, languageIds, languageIds.Length);
        }

        public int Transcribe(IntPtr context, float[] samples, string language, int threads, string prompt, IntPtr abortFlag)
        {
            return _transcribe(context, samples, samples.Length, Utf8.Bytes(language), threads, prompt == null ? null : Utf8.Bytes(prompt), abortFlag);
        }

        public int SegmentCount(IntPtr context)
        {
            return _segmentCount(context);
        }

        public string SegmentText(IntPtr context, int index)
        {
            return Utf8.Read(_segmentText(context, index)) ?? string.Empty;
        }

        private static T Bind<T>(IntPtr handle, WhisperPlatform platform, string name)
            where T : Delegate
        {
            var pointer = NativeLibraryLoader.Symbol(handle, platform, name);
            if (pointer == IntPtr.Zero)
            {
                throw new EntryPointNotFoundException("no function " + name);
            }

            return Marshal.GetDelegateForFunctionPointer<T>(pointer);
        }

        internal static class Utf8
        {
            // 終端の 0 を付けた UTF-8。Marshal の既定は Windows で ANSI になり、日本語のパスを壊すので使わない。
            public static byte[] Bytes(string text)
            {
                var length = Encoding.UTF8.GetByteCount(text);
                var bytes = new byte[length + 1];
                Encoding.UTF8.GetBytes(text, 0, text.Length, bytes, 0);
                return bytes;
            }

            public static string Read(IntPtr pointer)
            {
                if (pointer == IntPtr.Zero)
                {
                    return null;
                }

                var length = 0;
                while (Marshal.ReadByte(pointer, length) != 0)
                {
                    length++;
                }

                var bytes = new byte[length];
                Marshal.Copy(pointer, bytes, 0, length);
                return Encoding.UTF8.GetString(bytes);
            }
        }

        private static class NativeLibraryLoader
        {
            private const int _rtldNow = 2;
            private const uint _loadWithAlteredSearchPath = 0x00000008;

            public static IntPtr Open(string path, WhisperPlatform platform, out string failure)
            {
                failure = null;
                try
                {
                    switch (platform)
                    {
                        case WhisperPlatform.Windows:
                            {
                                var module = Kernel32.LoadLibraryExW(path, IntPtr.Zero, _loadWithAlteredSearchPath);
                                if (module == IntPtr.Zero)
                                {
                                    failure = "could not load " + path + ": " + new Win32Exception(Marshal.GetLastWin32Error()).Message;
                                }

                                return module;
                            }

                        case WhisperPlatform.MacOS:
                            return Opened(path, MacDl.Open(path, _rtldNow), MacDl.Error, out failure);
                        case WhisperPlatform.Linux:
                            try
                            {
                                return Opened(path, LinuxDl.Open(path, _rtldNow), LinuxDl.Error, out failure);
                            }
                            catch (DllNotFoundException)
                            {
                                // glibc 2.34 からは dlopen が libc にあり、libdl.so.2 の無い環境もある。
                                return Opened(path, LinuxLibc.Open(path, _rtldNow), LinuxLibc.Error, out failure);
                            }

                        default:
                            failure = "whisper has no library for " + platform;
                            return IntPtr.Zero;
                    }
                }
                catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
                {
                    failure = "could not load " + path + ": the system loader is unavailable (" + e.Message + ")";
                    return IntPtr.Zero;
                }
            }

            public static IntPtr Symbol(IntPtr handle, WhisperPlatform platform, string name)
            {
                switch (platform)
                {
                    case WhisperPlatform.Windows:
                        return Kernel32.GetProcAddress(handle, name);
                    case WhisperPlatform.MacOS:
                        return MacDl.Symbol(handle, name);
                    case WhisperPlatform.Linux:
                        try
                        {
                            return LinuxDl.Symbol(handle, name);
                        }
                        catch (DllNotFoundException)
                        {
                            return LinuxLibc.Symbol(handle, name);
                        }

                    default:
                        return IntPtr.Zero;
                }
            }

            private static IntPtr Opened(string path, IntPtr handle, Func<IntPtr> error, out string failure)
            {
                failure = handle == IntPtr.Zero ? "could not load " + path + ": " + (Utf8.Read(error()) ?? "unknown error") : null;
                return handle;
            }
        }

        private static class Kernel32
        {
            [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);

            [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true, SetLastError = true)]
            public static extern IntPtr GetProcAddress(IntPtr module, string name);
        }

        private static class MacDl
        {
            private const string _library = "/usr/lib/libSystem.B.dylib";

            [DllImport(_library, EntryPoint = "dlopen")]
            public static extern IntPtr Open(string path, int mode);

            [DllImport(_library, EntryPoint = "dlsym")]
            public static extern IntPtr Symbol(IntPtr handle, string name);

            [DllImport(_library, EntryPoint = "dlerror")]
            public static extern IntPtr Error();
        }

        private static class LinuxDl
        {
            private const string _library = "libdl.so.2";

            [DllImport(_library, EntryPoint = "dlopen")]
            public static extern IntPtr Open(string path, int mode);

            [DllImport(_library, EntryPoint = "dlsym")]
            public static extern IntPtr Symbol(IntPtr handle, string name);

            [DllImport(_library, EntryPoint = "dlerror")]
            public static extern IntPtr Error();
        }

        private static class LinuxLibc
        {
            private const string _library = "libc.so.6";

            [DllImport(_library, EntryPoint = "dlopen")]
            public static extern IntPtr Open(string path, int mode);

            [DllImport(_library, EntryPoint = "dlsym")]
            public static extern IntPtr Symbol(IntPtr handle, string name);

            [DllImport(_library, EntryPoint = "dlerror")]
            public static extern IntPtr Error();
        }
    }
}
