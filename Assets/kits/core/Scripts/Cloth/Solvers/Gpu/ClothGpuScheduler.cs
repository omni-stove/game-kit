using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;

namespace GameKit.Cloth
{
    public sealed class ClothGpuScheduler : IDisposable
    {
        public const ComputeQueueType DefaultQueueType = ComputeQueueType.Background;

        private static readonly List<ClothGpuScheduler> AutoFlushed = new List<ClothGpuScheduler>();
        private static ClothGpuScheduler _shared;

            private readonly CommandBuffer _commands;
        private readonly CommandBuffer _waitCommands;
        private readonly HashSet<ClothGpuSolver> _pending = new HashSet<ClothGpuSolver>();
        private GraphicsFence _fence;
        private bool _fencePending;
        private bool _logged;

        public ClothGpuScheduler(
            IClothGpuCapabilities capabilities = null,
            bool flushAfterLateUpdate = true,
            ComputeQueueType queueType = DefaultQueueType)
        {
            if (!Enum.IsDefined(typeof(ComputeQueueType), queueType))
            {
                throw new ArgumentOutOfRangeException(nameof(queueType), queueType, "is not a compute queue type");
            }

            Queue = ChooseQueue(capabilities ?? ClothSystemGpuCapabilities.Instance);
            QueueType = queueType;
            FlushesAfterLateUpdate = flushAfterLateUpdate;
            _commands = new CommandBuffer { name = nameof(ClothGpuScheduler) };
            if (Queue == ClothGpuQueue.Async)
            {
                // 非同期のキューで流せない命令を積んだら記録の時点で例外になるよう、流し先を先に告げる。
                _commands.SetExecutionFlags(CommandBufferExecutionFlags.AsyncCompute);
                _waitCommands = new CommandBuffer { name = nameof(ClothGpuScheduler) + ".Wait" };
                _waitCommands.SetExecutionFlags(CommandBufferExecutionFlags.AsyncCompute);
                RenderPipelineManager.beginContextRendering += OnBeginContextRendering;
                Camera.onPreCull += OnPreCull;
            }

            if (flushAfterLateUpdate)
            {
                if (AutoFlushed.Count == 0)
                {
                    SetInPlayerLoop(true);
                }

                AutoFlushed.Add(this);
            }
        }

        // 布ごとに作ると CommandBuffer がまとまらないので、ClothDeformer などは既定でこの 1 つを使う。
        public static ClothGpuScheduler Shared
        {
            get
            {
                if (_shared == null || _shared.IsDisposed)
                {
                    _shared = new ClothGpuScheduler();
                    Application.quitting -= DisposeShared;
                    Application.quitting += DisposeShared;
                }

                return _shared;
            }
        }

        public ClothGpuQueue Queue { get; }

        public ComputeQueueType QueueType { get; }

        public bool FlushesAfterLateUpdate { get; }

        public bool IsDisposed { get; private set; }

        public int PendingCount => _pending.Count;

        public bool IsComputeInFlight => _fencePending;

        public static ClothGpuQueue ChooseQueue(IClothGpuCapabilities capabilities)
        {
            if (capabilities == null)
            {
                throw new ArgumentNullException(nameof(capabilities));
            }

            // 非同期のキューは描画のキューと GraphicsFence でしか待ち合わせられないので、片方だけでは使えない。
            return capabilities.SupportsAsyncCompute && capabilities.SupportsGraphicsFence ? ClothGpuQueue.Async : ClothGpuQueue.Normal;
        }

        public void Flush()
        {
            ThrowIfDisposed();
            if (_pending.Count == 0)
            {
                return;
            }

            try
            {
                if (Queue == ClothGpuQueue.Async)
                {
                    // 記録済みの命令の頭には待ちを足せないので、描画のキューの fence を待つだけの別の記録を先に同じキューへ流す。
                    // 描画のキューで先に書いた SetData と前のフレームの描画が済んでから、Dispatch が走る。
                    var renderFence = Graphics.CreateGraphicsFence(GraphicsFenceType.AsyncQueueSynchronisation, SynchronisationStageFlags.AllGPUOperations);
                    _waitCommands.Clear();
                    _waitCommands.WaitOnAsyncGraphicsFence(renderFence, SynchronisationStageFlags.ComputeProcessing);
                    Graphics.ExecuteCommandBufferAsync(_waitCommands, QueueType);
                    _fence = _commands.CreateGraphicsFence(GraphicsFenceType.AsyncQueueSynchronisation, SynchronisationStageFlags.ComputeProcessing);
                    Graphics.ExecuteCommandBufferAsync(_commands, QueueType);
                    _fencePending = true;
                }
                else
                {
                    Graphics.ExecuteCommandBuffer(_commands);
                }
            }
            finally
            {
                _pending.Clear();
                _commands.Clear();
            }

            LogQueueOnce();
        }

        public void WaitForCompute()
        {
            if (!_fencePending)
            {
                return;
            }

            _fencePending = false;
            Graphics.WaitOnAsyncGraphicsFence(_fence);
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            try
            {
                Flush();
                WaitForCompute();
            }
            finally
            {
                IsDisposed = true;
                _pending.Clear();
                if (Queue == ClothGpuQueue.Async)
                {
                    RenderPipelineManager.beginContextRendering -= OnBeginContextRendering;
                    Camera.onPreCull -= OnPreCull;
                }

                if (AutoFlushed.Remove(this) && AutoFlushed.Count == 0)
                {
                    SetInPlayerLoop(false);
                }

                _commands.Release();
                _waitCommands?.Release();
                if (_shared == this)
                {
                    _shared = null;
                }
            }
        }

        internal CommandBuffer Commands => _commands;

        // 布は CPU から SetData でバッファを書くので、同じ布の前の記録が流れ、その計算が終わってから書く。
        internal void PrepareUpload(ClothGpuSolver solver)
        {
            ThrowIfDisposed();
            if (_pending.Contains(solver))
            {
                Flush();
            }

            WaitForCompute();
        }

        internal void Submit(ClothGpuSolver solver)
        {
            _pending.Add(solver);
        }

        // 記録の中の命令は流すまでバッファを指したままなので、布がバッファを手放す前や読み戻す前に流す。
        internal void Settle(ClothGpuSolver solver)
        {
            if (IsDisposed)
            {
                return;
            }

            if (_pending.Contains(solver))
            {
                Flush();
            }

            WaitForCompute();
        }

        private void LogQueueOnce()
        {
            if (_logged)
            {
                return;
            }

            _logged = true;
            Debug.Log(Queue == ClothGpuQueue.Async
                ? $"{ClothDeformer.LogTag} the GPU cloth runs on the async compute queue ({QueueType})"
                : $"{ClothDeformer.LogTag} async compute is not available on {SystemInfo.graphicsDeviceType}; the GPU cloth runs on the normal queue");
        }

        private void OnBeginContextRendering(ScriptableRenderContext context, List<Camera> cameras)
        {
            WaitForCompute();
        }

        // 組み込みの描画パイプラインは beginContextRendering を呼ばないので、カメラごとの呼び出しで待つ。
        private void OnPreCull(Camera camera)
        {
            WaitForCompute();
        }

        private void ThrowIfDisposed()
        {
            if (IsDisposed)
            {
                throw new ObjectDisposedException(nameof(ClothGpuScheduler));
            }
        }

        private static void FlushAll()
        {
            // Flush の中で例外が出ても、ほかの scheduler の布を止めない。
            for (var i = AutoFlushed.Count - 1; i >= 0; i--)
            {
                try
                {
                    AutoFlushed[i].Flush();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        private static void DisposeShared()
        {
            Application.quitting -= DisposeShared;
            _shared?.Dispose();
            _shared = null;
        }

        // Domain Reload を切った Play では static が前の回のまま残るので、Play の始まりに捨てる。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            foreach (var scheduler in AutoFlushed.ToArray())
            {
                scheduler.Dispose();
            }

            AutoFlushed.Clear();
            _shared = null;
            SetInPlayerLoop(false);
        }

        // LateUpdate で骨を動かすスクリプトより後に流すため、MonoBehaviour の LateUpdate の順ではなく PlayerLoop の直後に差し込む。
        private static void SetInPlayerLoop(bool present)
        {
            var root = PlayerLoop.GetCurrentPlayerLoop();
            var phases = root.subSystemList;
            if (phases == null)
            {
                return;
            }

            for (var i = 0; i < phases.Length; i++)
            {
                if (phases[i].type != typeof(PreLateUpdate))
                {
                    continue;
                }

                var systems = new List<PlayerLoopSystem>(phases[i].subSystemList ?? Array.Empty<PlayerLoopSystem>());
                var removed = systems.RemoveAll(system => system.type == typeof(ClothGpuScheduler));
                if (!present && removed == 0)
                {
                    return;
                }

                if (present)
                {
                    var lateUpdate = systems.FindIndex(system => system.type == typeof(PreLateUpdate.ScriptRunBehaviourLateUpdate));
                    systems.Insert(lateUpdate < 0 ? systems.Count : lateUpdate + 1, new PlayerLoopSystem
                    {
                        type = typeof(ClothGpuScheduler),
                        updateDelegate = FlushAll,
                    });
                }

                phases[i].subSystemList = systems.ToArray();
                root.subSystemList = phases;
                PlayerLoop.SetPlayerLoop(root);
                return;
            }
        }
    }
}
