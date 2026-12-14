using System;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Effekseer
{
    // 並べたエフェクトを終わるたびに出し直し、どれが出たかを Console で追えるようにする見本の台。
    public sealed class EffekseerShowcase : MonoBehaviour
    {
        public const string LogTag = "[Effekseer]";
        public const int DefaultColumns = 4;
        public const float DefaultSpacing = 4f;
        public const float DefaultReplayDelay = 1f;

        [SerializeField, Tooltip("並べて出すエフェクト。左の奥から順に並ぶ")]
        private EffectReference[] _effects = Array.Empty<EffectReference>();

        [SerializeField, Min(1), Tooltip("1 列に並べる数")]
        private int _columns = DefaultColumns;

        [SerializeField, Min(0f), Tooltip("隣のエフェクトとの間 (m)")]
        private float _spacing = DefaultSpacing;

        [SerializeField, Min(0f), Tooltip("エフェクトが終わってから出し直すまでの秒数")]
        private float _replayDelay = DefaultReplayDelay;

        private IEffectHandle[] _handles = Array.Empty<IEffectHandle>();
        private float[] _waits = Array.Empty<float>();

        public EffectReference[] Effects
        {
            get => _effects;
            set
            {
                _effects = value ?? Array.Empty<EffectReference>();
                FitSlots();
            }
        }

        public int Columns
        {
            get => _columns;
            set => _columns = Mathf.Max(1, value);
        }

        public float Spacing
        {
            get => _spacing;
            set => _spacing = Mathf.Max(0f, value);
        }

        public float ReplayDelay
        {
            get => _replayDelay;
            set => _replayDelay = Mathf.Max(0f, value);
        }

        // 列はこの台の右 (x)、行は奥 (z) へ並べ、全体の真ん中を台の位置に合わせる。
        public static Vector3 SlotOffset(int index, int count, int columns, float spacing)
        {
            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "must be positive");
            }

            if (index < 0 || index >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "must be in [0, " + count + ")");
            }

            var perRow = Mathf.Min(Mathf.Max(1, columns), count);
            var rows = ((count - 1) / perRow) + 1;
            var column = index % perRow;
            var row = index / perRow;
            return new Vector3((column - ((perRow - 1) * 0.5f)) * spacing, 0f, (row - ((rows - 1) * 0.5f)) * spacing);
        }

        public static string FormatPlayLog(string effectName, int index, int count, Vector3 position)
        {
            return LogTag + " played '" + effectName + "' (" + (index + 1) + "/" + count + ") at " + position.ToString("F1");
        }

        public void PlayAll()
        {
            _handles = new IEffectHandle[_effects.Length];
            _waits = new float[_effects.Length];
            for (var i = 0; i < _effects.Length; i++)
            {
                PlayAt(i);
            }
        }

        // Update の外から進められるようにしたのは、Edit Mode では Update が呼ばれないため。
        public void Tick(float deltaTime)
        {
            // インスペクタの編集は setter を通らず _effects だけが替わるため、ここでも長さを合わせる。
            if (_handles.Length != _effects.Length)
            {
                FitSlots();
            }

            for (var i = 0; i < _handles.Length; i++)
            {
                if (_handles[i] == null || !_handles[i].IsFinished)
                {
                    continue;
                }

                _waits[i] += Mathf.Max(0f, deltaTime);
                if (_waits[i] >= _replayDelay)
                {
                    PlayAt(i);
                }
            }
        }

        private void Start()
        {
            if (_effects.Length == 0)
            {
                Debug.LogWarning(LogTag + " the showcase on '" + name + "' has no effects to play", this);
                return;
            }

            PlayAll();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            foreach (var handle in _handles)
            {
                handle?.Stop(true);
            }
        }

        // 再生中に配列を替えても Tick が古い長さで添字を引かないよう、溢れた欄は止めてから詰める。
        private void FitSlots()
        {
            var count = _effects.Length;
            for (var i = count; i < _handles.Length; i++)
            {
                _handles[i]?.Stop(true);
            }

            Array.Resize(ref _handles, count);
            Array.Resize(ref _waits, count);
        }

        private void PlayAt(int index)
        {
            _waits[index] = 0f;
            var reference = _effects[index];
            if (!reference.IsSet)
            {
                // 空の欄を出し直し続けないよう、終わらないものとして据え置く。
                _handles[index] = null;
                Debug.LogWarning(LogTag + " slot " + (index + 1) + " on '" + name + "' has no effect", this);
                return;
            }

            var position = transform.TransformPoint(SlotOffset(index, _effects.Length, _columns, _spacing));
            _handles[index] = reference.Play(position, transform.rotation, transform, () => null);
            var asset = reference.Asset;
            var source = asset != null && asset.IsPlayable ? (UnityEngine.Object)asset : reference.Prefab;
            Debug.Log(FormatPlayLog(source.name, index, _effects.Length, position), this);
        }
    }
}
