using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace GameKit.Cloth
{
    public sealed class ClothDctPlayback : IDisposable
    {
        public const string DecodeResourcePath = "GameKitCloth/ClothDctDecode";
        public const string DecodeKernelName = "Decode";

        private static readonly int BasisId = Shader.PropertyToID("_Basis");
        private static readonly int AdvanceId = Shader.PropertyToID("_Advance");
        private static readonly int NextId = Shader.PropertyToID("_Next");
        private static readonly int StateId = Shader.PropertyToID("_State");
        private static readonly int TargetId = Shader.PropertyToID("_Target");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int HeightId = Shader.PropertyToID("_Height");
        private static readonly int BlocksXId = Shader.PropertyToID("_BlocksX");
        private static readonly int PaddedWidthId = Shader.PropertyToID("_PaddedWidth");
        private static readonly int ResetId = Shader.PropertyToID("_Reset");
        private static readonly int HasAdvanceId = Shader.PropertyToID("_HasAdvance");
        private static readonly int HasNextId = Shader.PropertyToID("_HasNext");
        private static readonly int NextFromZeroId = Shader.PropertyToID("_NextFromZero");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");

        private readonly ClothDctDecoder _decoder;
        private readonly ComputeShader _shader;
        private readonly int _kernel;

        private ComputeBuffer _basis;
        private ComputeBuffer _state;
        private ComputeBuffer _advance;
        private ComputeBuffer _next;
        private float[] _advanceData;
        private float[] _nextData;
        private RenderTexture _scratchTarget;
        private int _gpuFrame = -1;

        private int _nextStart = -1;
        private int _nextTo = -1;
        private float[] _toState;
        private int _toStateFrame = -1;
        private ushort[] _halfs;
        private Texture2D _upload;

        // Compute Shader が使えないときは同じ ClothDctDecoder で CPU から展開し、どの環境でも同じ形を出す。
        public ClothDctPlayback(ClothDctDecoder decoder, ComputeShader shader, bool allowGpu)
        {
            _decoder = decoder ?? throw new ArgumentNullException(nameof(decoder));
            if (allowGpu && TryResolve(shader, out var resolved, out var kernel))
            {
                _shader = resolved;
                _kernel = kernel;
                UsesGpu = true;
            }
        }

        public bool UsesGpu { get; }

        public ClothDctGrid Grid => _decoder.Grid;

        public int FrameCount => _decoder.FrameCount;

        public int DecodedFrame => UsesGpu ? _gpuFrame : _decoder.Current;

        public static bool TryResolve(ComputeShader shader, out ComputeShader resolved, out int kernel)
        {
            resolved = null;
            kernel = -1;
            if (!SystemInfo.supportsComputeShaders
                || !SystemInfo.IsFormatSupported(ClothBakedClip.PositionFormat, GraphicsFormatUsage.LoadStore))
            {
                return false;
            }

            var candidate = shader != null ? shader : Resources.Load<ComputeShader>(DecodeResourcePath);
            // 差し替えた Compute Shader に kernel が欠けていると FindKernel が例外を投げるので、先に HasKernel で確かめる。
            if (candidate == null || !candidate.HasKernel(DecodeKernelName))
            {
                return false;
            }

            var found = candidate.FindKernel(DecodeKernelName);
            if (!candidate.IsSupported(found))
            {
                return false;
            }

            resolved = candidate;
            kernel = found;
            return true;
        }

        public void Write(ClothBakedFrame frame, RenderTexture target)
        {
            CheckFrame(frame);
            CheckTarget(target);
            if (!target.IsCreated())
            {
                target.Create();
            }

            if (UsesGpu)
            {
                WriteGpu(frame, target);
            }
            else
            {
                WriteCpu(frame, target);
            }
        }

        public void Dispose()
        {
            _basis?.Release();
            _state?.Release();
            _advance?.Release();
            _next?.Release();
            _basis = null;
            _state = null;
            _advance = null;
            _next = null;
            Destroy(_scratchTarget);
            Destroy(_upload);
            _scratchTarget = null;
            _upload = null;
            _gpuFrame = -1;
            _nextStart = -1;
            _nextTo = -1;
            _toStateFrame = -1;
        }

        private void WriteGpu(ClothBakedFrame frame, RenderTexture target)
        {
            EnsureGpuBuffers();
            var reset = _gpuFrame < 0 || frame.From < _gpuFrame;
            var first = reset ? 0 : _gpuFrame + 1;
            var hasAdvance = first <= frame.From;
            if (hasAdvance)
            {
                _decoder.Accumulate(first, frame.From, _advanceData);
                _advance.SetData(_advanceData);
            }

            var hasNext = frame.To != frame.From && frame.Blend > 0f;
            var nextFromZero = frame.To < frame.From;
            if (hasNext)
            {
                var nextStart = nextFromZero ? 0 : frame.From + 1;
                if (_nextStart != nextStart || _nextTo != frame.To)
                {
                    _decoder.Accumulate(nextStart, frame.To, _nextData);
                    _next.SetData(_nextData);
                    _nextStart = nextStart;
                    _nextTo = frame.To;
                }
            }

            var grid = _decoder.Grid;
            var output = target.enableRandomWrite ? target : ScratchTarget(target);
            _shader.SetBuffer(_kernel, BasisId, _basis);
            _shader.SetBuffer(_kernel, AdvanceId, _advance);
            _shader.SetBuffer(_kernel, NextId, _next);
            _shader.SetBuffer(_kernel, StateId, _state);
            _shader.SetTexture(_kernel, TargetId, output);
            _shader.SetInt(WidthId, grid.Width);
            _shader.SetInt(HeightId, grid.Height);
            _shader.SetInt(BlocksXId, grid.BlocksX);
            _shader.SetInt(PaddedWidthId, grid.PaddedWidth);
            _shader.SetInt(ResetId, reset ? 1 : 0);
            _shader.SetInt(HasAdvanceId, hasAdvance ? 1 : 0);
            _shader.SetInt(HasNextId, hasNext ? 1 : 0);
            _shader.SetInt(NextFromZeroId, nextFromZero ? 1 : 0);
            _shader.SetFloat(BlendId, hasNext ? frame.Blend : 0f);
            _shader.Dispatch(_kernel, grid.BlocksX, grid.BlocksY, 1);
            _gpuFrame = frame.From;

            if (output != target)
            {
                Copy(output, target);
            }
        }

        private void WriteCpu(ClothBakedFrame frame, RenderTexture target)
        {
            var grid = _decoder.Grid;
            _decoder.Seek(frame.From);
            var from = _decoder.State;
            var hasNext = frame.To != frame.From && frame.Blend > 0f;
            if (hasNext)
            {
                _toState ??= new float[grid.StateLength];
                if (_toStateFrame != frame.To)
                {
                    _decoder.Peek(frame.To, _toState);
                    _toStateFrame = frame.To;
                }
            }

            _halfs ??= new ushort[grid.Width * grid.Height * 4];
            var one = Mathf.FloatToHalf(1f);
            for (var y = 0; y < grid.Height; y++)
            {
                for (var x = 0; x < grid.Width; x++)
                {
                    var texel = (y * grid.Width + x) * 4;
                    for (var c = 0; c < ClothDctCodec.ChannelCount; c++)
                    {
                        var index = grid.StateIndex(x, y, c);
                        var a = from[index];
                        var value = hasNext ? a + (_toState[index] - a) * frame.Blend : a;
                        _halfs[texel + c] = Mathf.FloatToHalf(value);
                    }

                    _halfs[texel + 3] = one;
                }
            }

            if (_upload == null)
            {
                _upload = new Texture2D(grid.Width, grid.Height, ClothBakedClip.PositionFormat, TextureCreationFlags.None)
                {
                    name = "ClothDctUpload",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            _upload.SetPixelData(_halfs, 0);
            _upload.Apply(false, false);
            Copy(_upload, target);
        }

        private void EnsureGpuBuffers()
        {
            if (_basis != null)
            {
                return;
            }

            var grid = _decoder.Grid;
            var basis = new float[ClothDctCodec.BlockArea];
            for (var i = 0; i < basis.Length; i++)
            {
                basis[i] = ClothDctCodec.Basis[i];
            }

            _basis = new ComputeBuffer(basis.Length, sizeof(float));
            _basis.SetData(basis);
            _state = new ComputeBuffer(grid.StateLength, sizeof(float));
            _advance = new ComputeBuffer(grid.CoefficientCount, sizeof(float));
            _next = new ComputeBuffer(grid.CoefficientCount, sizeof(float));
            _advanceData = new float[grid.CoefficientCount];
            _nextData = new float[grid.CoefficientCount];
            _gpuFrame = -1;
            _nextStart = -1;
            _nextTo = -1;
        }

        // 渡された RenderTexture が書き込み口を持たないときは、書き込める作業用へ書いてから写す。呼ぶ側の RenderTexture の作り方を縛らないため。
        private RenderTexture ScratchTarget(RenderTexture target)
        {
            if (_scratchTarget == null)
            {
                _scratchTarget = new RenderTexture(target.width, target.height, 0, ClothBakedClip.PositionFormat)
                {
                    name = "ClothDctScratch",
                    hideFlags = HideFlags.HideAndDontSave,
                    enableRandomWrite = true,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                _scratchTarget.Create();
            }

            return _scratchTarget;
        }

        private static void Copy(Texture source, RenderTexture target)
        {
            var needed = source is RenderTexture ? CopyTextureSupport.Basic : CopyTextureSupport.Basic | CopyTextureSupport.TextureToRT;
            if ((SystemInfo.copyTextureSupport & needed) == needed)
            {
                Graphics.CopyTexture(source, target);
                return;
            }

            Graphics.Blit(source, target);
        }

        private void CheckFrame(ClothBakedFrame frame)
        {
            var count = _decoder.FrameCount;
            if (frame.From < 0 || frame.From >= count || frame.To < 0 || frame.To >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(frame), frame, $"must stay within frames 0 to {count - 1}");
            }

            if (!(frame.Blend >= 0f && frame.Blend <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(frame), frame, "must blend by 0 to 1");
            }
        }

        private void CheckTarget(RenderTexture target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (target.graphicsFormat != ClothBakedClip.PositionFormat)
            {
                throw new ArgumentException(
                    $"cloth dct playback writes {ClothBakedClip.PositionFormat}, but the target is {target.graphicsFormat}", nameof(target));
            }

            var grid = _decoder.Grid;
            if (target.width != grid.Width || target.height != grid.Height)
            {
                throw new ArgumentException(
                    $"cloth dct playback writes {grid.Width}x{grid.Height}, but the target is {target.width}x{target.height}", nameof(target));
            }
        }

        private static void Destroy(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }
    }
}
