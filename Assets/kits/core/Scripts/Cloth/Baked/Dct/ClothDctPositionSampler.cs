using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    // GPU で展開した位置は描くためだけにあり読み戻すと待ちが生じるので、頂点の位置が要る側には同じ符号から CPU で復元して渡す。
    public sealed class ClothDctPositionSampler
    {
        private readonly ClothDctClip _clip;
        private readonly ClothDctDecoder _decoder;
        private float[] _toState;
        private int _toStateFrame = -1;

        public ClothDctPositionSampler(ClothDctClip clip)
        {
            _clip = clip != null ? clip : throw new ArgumentNullException(nameof(clip));
            _decoder = clip.CreateDecoder();
        }

        public ClothDctClip Clip => _clip;

        public void Read(ClothBakedFrame frame, List<Vector3> positions)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            if (_clip == null)
            {
                throw new InvalidOperationException("the cloth dct clip was destroyed");
            }

            var count = _decoder.FrameCount;
            if (frame.From < 0 || frame.From >= count || frame.To < 0 || frame.To >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(frame), frame, $"must stay within frames 0 to {count - 1}");
            }

            if (!(frame.Blend >= 0f && frame.Blend <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(frame), frame, "must blend by 0 to 1");
            }

            var clip = _clip.Clip;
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

            positions.Clear();
            var normalized = Vector3.zero;
            for (var v = 0; v < clip.VertexCount; v++)
            {
                var texel = clip.Texels[v];
                for (var c = 0; c < ClothDctCodec.ChannelCount; c++)
                {
                    var index = grid.StateIndex(texel.x, texel.y, c);
                    var a = from[index];
                    normalized[c] = hasNext ? a + (_toState[index] - a) * frame.Blend : a;
                }

                positions.Add(clip.Denormalize(normalized));
            }
        }
    }
}
