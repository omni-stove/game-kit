using System;

namespace GameKit.Core
{
    // bytes は InputReplay.InputBytes の長さで、0 で埋めて渡す。小数は InputReplayBytes でビットのまま書く。
    public delegate void InputReplayEncoder<in TInput>(TInput input, Span<byte> bytes);
}
