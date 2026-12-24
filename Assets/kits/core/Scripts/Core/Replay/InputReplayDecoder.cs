using System;

namespace GameKit.Core
{
    public delegate TInput InputReplayDecoder<out TInput>(ReadOnlySpan<byte> bytes);
}
