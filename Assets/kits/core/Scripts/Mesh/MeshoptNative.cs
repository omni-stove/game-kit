using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace GameKit.Meshes
{
    // Tools~/meshopt が作る gamekit_meshopt の関数。meshoptimizer.h の C API をそのまま呼ぶ。
    // 置き場所をデータで替えられるよう、[DllImport] の決まった名前で探させず、パスを指して開いて関数を引く。
    public sealed class MeshoptNative
    {
        // meshopt_simplify が options と result_error を取る形になった版。MESHOPTIMIZER_VERSION の値 (0.22 → 220)。
        public const int MinimumVersion = 220;

        // meshoptimizer.h の meshopt_SimplifyLockBorder。
        public const uint SimplifyLockBorder = 1;

        private MeshoptNative()
        {
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int VersionFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate UIntPtr SimplifyFn(
            uint[] destination,
            uint[] indices,
            UIntPtr indexCount,
            float[] vertexPositions,
            UIntPtr vertexCount,
            UIntPtr vertexPositionsStride,
            UIntPtr targetIndexCount,
            float targetError,
            uint options,
            out float resultError);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void VertexCacheFn(uint[] destination, uint[] indices, UIntPtr indexCount, UIntPtr vertexCount);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OverdrawFn(
            uint[] destination,
            uint[] indices,
            UIntPtr indexCount,
            float[] vertexPositions,
            UIntPtr vertexCount,
            UIntPtr vertexPositionsStride,
            float threshold);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate UIntPtr VertexFetchFn(uint[] destination, uint[] indices, UIntPtr indexCount, uint[] vertices, UIntPtr vertexCount, UIntPtr vertexSize);

        private SimplifyFn _simplify;
        private VertexCacheFn _vertexCache;
        private OverdrawFn _overdraw;
        private VertexFetchFn _vertexFetch;

        public string Path { get; private set; }

        public int Version { get; private set; }

        // 開けなければ null を返し、failure に理由を入れる。開いたライブラリは閉じない (呼んでいる途中の関数を消さないため)。
        public static MeshoptNative Load(string path, MeshoptPlatform platform, out string failure)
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
                var version = Bind<VersionFn>(handle, platform, "gkm_version")();
                if (version < MinimumVersion)
                {
                    failure = path + " is meshoptimizer " + version + ", but this kit needs " + MinimumVersion + " or later; run make meshopt again";
                    return null;
                }

                var native = new MeshoptNative
                {
                    Path = path,
                    Version = version,
                    _simplify = Bind<SimplifyFn>(handle, platform, "meshopt_simplify"),
                    _vertexCache = Bind<VertexCacheFn>(handle, platform, "meshopt_optimizeVertexCache"),
                    _overdraw = Bind<OverdrawFn>(handle, platform, "meshopt_optimizeOverdraw"),
                    _vertexFetch = Bind<VertexFetchFn>(handle, platform, "meshopt_optimizeVertexFetch"),
                };
                failure = null;
                return native;
            }
            catch (EntryPointNotFoundException e)
            {
                failure = path + " is not a gamekit_meshopt library: " + e.Message;
                return null;
            }
        }

        // positions は x, y, z を頂点の順に詰めたもの。返す配列の長さが残った index の数。
        public uint[] Simplify(uint[] indices, float[] positions, int targetIndexCount, float targetError, uint options, out float resultError)
        {
            var vertexCount = CheckTriangles(indices, positions);
            if (targetIndexCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(targetIndexCount), targetIndexCount, "must not be negative");
            }

            var destination = new uint[indices.Length];
            var count = _simplify(
                destination,
                indices,
                (UIntPtr)indices.Length,
                positions,
                (UIntPtr)vertexCount,
                (UIntPtr)(sizeof(float) * 3),
                (UIntPtr)targetIndexCount,
                targetError,
                options,
                out resultError);
            return Trim(destination, (int)count.ToUInt64());
        }

        public uint[] OptimizeVertexCache(uint[] indices, int vertexCount)
        {
            CheckIndices(indices, vertexCount);
            var destination = new uint[indices.Length];
            _vertexCache(destination, indices, (UIntPtr)indices.Length, (UIntPtr)vertexCount);
            return destination;
        }

        public uint[] OptimizeOverdraw(uint[] indices, float[] positions, float threshold)
        {
            var vertexCount = CheckTriangles(indices, positions);
            var destination = new uint[indices.Length];
            _overdraw(destination, indices, (UIntPtr)indices.Length, positions, (UIntPtr)vertexCount, (UIntPtr)(sizeof(float) * 3), threshold);
            return destination;
        }

        // 頂点の番号そのものを頂点として並べ替えさせ、新しい並びの各位置に元のどの頂点が来るかを返す。
        // 頂点の中身を渡さないのは、属性が流れ (stream) ごとに分かれていても、同じ並びを全部の流れと全部の段に当てるため。
        // indices は新しい番号に書き換わり、どの index も指さない頂点は返す並びから落ちる。
        public uint[] OptimizeVertexFetchOrder(uint[] indices, int vertexCount)
        {
            CheckIndices(indices, vertexCount);
            var identity = new uint[vertexCount];
            for (var i = 0; i < vertexCount; i++)
            {
                identity[i] = (uint)i;
            }

            var destination = new uint[vertexCount];
            var count = _vertexFetch(destination, indices, (UIntPtr)indices.Length, identity, (UIntPtr)vertexCount, (UIntPtr)sizeof(uint));
            return Trim(destination, (int)count.ToUInt64());
        }

        private static int CheckTriangles(uint[] indices, float[] positions)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            if (positions.Length % 3 != 0)
            {
                throw new ArgumentException("positions must hold x, y and z for each vertex", nameof(positions));
            }

            var vertexCount = positions.Length / 3;
            CheckIndices(indices, vertexCount);
            return vertexCount;
        }

        // meshopt は範囲外の index を確かめずに読むので、渡す前にここで止める。
        private static void CheckIndices(uint[] indices, int vertexCount)
        {
            if (indices == null)
            {
                throw new ArgumentNullException(nameof(indices));
            }

            if (indices.Length % 3 != 0)
            {
                throw new ArgumentException("indices must be whole triangles", nameof(indices));
            }

            if (vertexCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vertexCount), vertexCount, "must not be negative");
            }

            foreach (var index in indices)
            {
                if (index >= (uint)vertexCount)
                {
                    throw new ArgumentException("index " + index + " is outside the " + vertexCount + " vertices", nameof(indices));
                }
            }
        }

        private static uint[] Trim(uint[] values, int count)
        {
            if (count == values.Length)
            {
                return values;
            }

            var trimmed = new uint[count];
            Array.Copy(values, trimmed, count);
            return trimmed;
        }

        private static T Bind<T>(IntPtr handle, MeshoptPlatform platform, string name)
            where T : Delegate
        {
            var pointer = NativeLibraryLoader.Symbol(handle, platform, name);
            if (pointer == IntPtr.Zero)
            {
                throw new EntryPointNotFoundException("no function " + name);
            }

            return Marshal.GetDelegateForFunctionPointer<T>(pointer);
        }

        private static string ReadUtf8(IntPtr pointer)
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

        // GameKit.Runtime の WhisperNative と同じ開き方。GameKit.Mesh を音声の asmdef に頼らせないよう写して持つ。
        private static class NativeLibraryLoader
        {
            private const int _rtldNow = 2;
            private const uint _loadWithAlteredSearchPath = 0x00000008;

            public static IntPtr Open(string path, MeshoptPlatform platform, out string failure)
            {
                failure = null;
                try
                {
                    switch (platform)
                    {
                        case MeshoptPlatform.Windows:
                            {
                                var module = Kernel32.LoadLibraryExW(path, IntPtr.Zero, _loadWithAlteredSearchPath);
                                if (module == IntPtr.Zero)
                                {
                                    failure = "could not load " + path + ": " + new Win32Exception(Marshal.GetLastWin32Error()).Message;
                                }

                                return module;
                            }

                        case MeshoptPlatform.MacOS:
                            return Opened(path, MacDl.Open(path, _rtldNow), MacDl.Error, out failure);
                        case MeshoptPlatform.Linux:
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
                            failure = "meshopt has no library for " + platform;
                            return IntPtr.Zero;
                    }
                }
                catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
                {
                    failure = "could not load " + path + ": the system loader is unavailable (" + e.Message + ")";
                    return IntPtr.Zero;
                }
            }

            public static IntPtr Symbol(IntPtr handle, MeshoptPlatform platform, string name)
            {
                switch (platform)
                {
                    case MeshoptPlatform.Windows:
                        return Kernel32.GetProcAddress(handle, name);
                    case MeshoptPlatform.MacOS:
                        return MacDl.Symbol(handle, name);
                    case MeshoptPlatform.Linux:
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
                failure = handle == IntPtr.Zero ? "could not load " + path + ": " + (ReadUtf8(error()) ?? "unknown error") : null;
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
