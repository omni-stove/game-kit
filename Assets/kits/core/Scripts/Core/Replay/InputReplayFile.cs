using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GameKit.Core
{
    // 形: 先頭に "SKIR"・形の版・ヘッダーの決まった長さの欄・キットの Id、続いて入力のまとまり (刻みの数・入力のバイト列) と印 (刻み・番号) を並べる。数はすべてリトルエンディアン。
    // ReplayFile と目印を分けるのは、通信路の記録を入力の記録として読み違えないため。
    // 再生は最初の刻みから全部を流し直すので、ReplayFile のように途中で切れたファイルを読めたところまで使うことはせず、切れていれば断る。
    public static class InputReplayFile
    {
        public const string Extension = ".inputreplay";

        public const int FormatVersion = 1;

        public const int MaxTextLength = 128;

        // 1 刻みの入力はボタンと軸がいくつかで足りるので、これを超える長さは壊れたファイルとして読まない。
        public const int MaxInputBytes = 256;

        public const int FixedHeaderBytes = 4 + 4 + 8 + 4 + 8 + 8 + 4 + 8 + 2;

        private const int _markBytes = 4 + 4;

        // 数を読んだ時点では中身があるか分からないので、壊れた数で大きな領域を先に取らない。
        private const int _maxInitialCapacity = 1024;

        private static readonly byte[] _magic = { (byte)'S', (byte)'K', (byte)'I', (byte)'R' };
        private static readonly UTF8Encoding _utf8 = new UTF8Encoding(false, true);

        public static void Write(Stream stream, InputReplay replay)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (replay == null)
            {
                throw new ArgumentNullException(nameof(replay));
            }

            if (!stream.CanWrite)
            {
                throw new ArgumentException("the input replay stream must be writable", nameof(stream));
            }

            var header = replay.Header;
            var fixedPart = new byte[FixedHeaderBytes];
            _magic.CopyTo(fixedPart, 0);
            var span = fixedPart.AsSpan();
            BinaryPrimitives.WriteInt32LittleEndian(span.Slice(4), FormatVersion);
            BinaryPrimitives.WriteUInt64LittleEndian(span.Slice(8), header.ContentHash);
            BinaryPrimitives.WriteInt32LittleEndian(span.Slice(16), header.StepsPerSecond);
            BinaryPrimitives.WriteUInt64LittleEndian(span.Slice(20), header.Seed);
            BinaryPrimitives.WriteInt64LittleEndian(span.Slice(28), header.RecordedAtUtc.Ticks);
            BinaryPrimitives.WriteInt32LittleEndian(span.Slice(36), header.StepCount);
            BinaryPrimitives.WriteUInt64LittleEndian(span.Slice(40), header.FinalStateHash);
            BinaryPrimitives.WriteUInt16LittleEndian(span.Slice(48), (ushort)replay.InputBytes);
            stream.Write(fixedPart, 0, fixedPart.Length);
            WriteText(stream, header.KitId);

            var number = new byte[4];
            WriteInt32(stream, number, replay.Runs.Count);
            var input = new byte[replay.InputBytes];
            foreach (var run in replay.Runs)
            {
                WriteInt32(stream, number, run.Count);
                run.Input.CopyTo(input);
                stream.Write(input, 0, input.Length);
            }

            WriteInt32(stream, number, replay.Marks.Count);
            var mark = new byte[_markBytes];
            foreach (var m in replay.Marks)
            {
                BinaryPrimitives.WriteInt32LittleEndian(mark, m.Step);
                BinaryPrimitives.WriteInt32LittleEndian(mark.AsSpan(4), m.Id);
                stream.Write(mark, 0, mark.Length);
            }

            stream.Flush();
        }

        public static byte[] ToBytes(InputReplay replay)
        {
            using (var stream = new MemoryStream())
            {
                Write(stream, replay);
                return stream.ToArray();
            }
        }

        // ISaveStorage は文字で読み書きするので、バイト列を Base64 にして渡す。
        public static string ToText(InputReplay replay)
        {
            return Convert.ToBase64String(ToBytes(replay));
        }

        public static InputReplay FromText(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(text);
            }
            catch (FormatException e)
            {
                throw new InvalidDataException("the input replay text is not Base64", e);
            }

            using (var stream = new MemoryStream(bytes, false))
            {
                return Read(stream);
            }
        }

        public static InputReplay Read(Stream stream)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (!stream.CanRead)
            {
                throw new ArgumentException("the input replay stream must be readable", nameof(stream));
            }

            var fixedPart = new byte[FixedHeaderBytes];
            var filled = ReplayFile.Fill(stream, fixedPart, 0, fixedPart.Length);
            if (filled < _magic.Length || !new ReadOnlySpan<byte>(fixedPart, 0, _magic.Length).SequenceEqual(_magic))
            {
                throw new InvalidDataException("the file is not an input replay (no SKIR mark)");
            }

            if (filled < 8)
            {
                throw new InvalidDataException("the input replay ends before its format version");
            }

            var span = new ReadOnlySpan<byte>(fixedPart);
            var format = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(4));
            if (format != FormatVersion)
            {
                throw new InvalidDataException(
                    "the input replay is format " + ReplayFile.Text(format) + " but this build reads only format " + ReplayFile.Text(FormatVersion));
            }

            if (filled != fixedPart.Length)
            {
                throw new InvalidDataException("the input replay ends inside its header");
            }

            var contentHash = BinaryPrimitives.ReadUInt64LittleEndian(span.Slice(8));
            var stepsPerSecond = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(16));
            var seed = BinaryPrimitives.ReadUInt64LittleEndian(span.Slice(20));
            var recordedTicks = BinaryPrimitives.ReadInt64LittleEndian(span.Slice(28));
            var stepCount = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(36));
            var finalStateHash = BinaryPrimitives.ReadUInt64LittleEndian(span.Slice(40));
            var inputBytes = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(48));
            if (recordedTicks < DateTime.MinValue.Ticks || recordedTicks > DateTime.MaxValue.Ticks)
            {
                throw new InvalidDataException("the input replay's recording time is out of range");
            }

            if (inputBytes < 1 || inputBytes > MaxInputBytes)
            {
                throw new InvalidDataException(
                    "the input replay's inputs are " + ReplayFile.Text(inputBytes) + " bytes; from 1 to " + ReplayFile.Text(MaxInputBytes) + " are read");
            }

            var kitId = ReadText(stream, "kit id");
            InputReplayHeader header;
            try
            {
                header = new InputReplayHeader(
                    kitId, contentHash, stepsPerSecond, seed, new DateTime(recordedTicks, DateTimeKind.Utc), stepCount, finalStateHash);
            }
            catch (ArgumentException e)
            {
                throw new InvalidDataException("the input replay header is not valid: " + e.Message, e);
            }

            var number = new byte[4];
            var runCount = ReadCount(stream, number, "run count");
            if (runCount > stepCount)
            {
                throw new InvalidDataException(
                    "the input replay has " + ReplayFile.Text(runCount) + " runs for " + ReplayFile.Text(stepCount) + " steps");
            }

            var runs = new List<InputReplayRun>(Math.Min(runCount, _maxInitialCapacity));
            long steps = 0;
            for (var i = 0; i < runCount; i++)
            {
                var count = ReadCount(stream, number, "run " + ReplayFile.Text(i));
                if (count < 1)
                {
                    throw new InvalidDataException("run " + ReplayFile.Text(i) + " of the input replay covers no step");
                }

                steps += count;
                if (steps > stepCount)
                {
                    throw new InvalidDataException(
                        "the input replay's runs cover more than the " + ReplayFile.Text(stepCount) + " steps its header says");
                }

                var input = new byte[inputBytes];
                if (ReplayFile.Fill(stream, input, 0, input.Length) != input.Length)
                {
                    throw new InvalidDataException("the input replay ends inside run " + ReplayFile.Text(i));
                }

                runs.Add(new InputReplayRun(input, count));
            }

            if (steps != stepCount)
            {
                throw new InvalidDataException(
                    "the input replay's runs cover " + ReplayFile.Text(steps) + " steps but its header says " + ReplayFile.Text(stepCount));
            }

            var markCount = ReadCount(stream, number, "mark count");
            var marks = new List<InputReplayMark>(Math.Min(markCount, _maxInitialCapacity));
            var mark = new byte[_markBytes];
            var lastStep = 0;
            for (var i = 0; i < markCount; i++)
            {
                if (ReplayFile.Fill(stream, mark, 0, mark.Length) != mark.Length)
                {
                    throw new InvalidDataException("the input replay ends inside mark " + ReplayFile.Text(i));
                }

                var step = BinaryPrimitives.ReadInt32LittleEndian(mark);
                if (step < lastStep || step > stepCount)
                {
                    throw new InvalidDataException(
                        "mark " + ReplayFile.Text(i) + " of the input replay is at step " + ReplayFile.Text(step) + "; marks go in step order from "
                        + ReplayFile.Text(lastStep) + " to " + ReplayFile.Text(stepCount));
                }

                lastStep = step;
                marks.Add(new InputReplayMark(step, BinaryPrimitives.ReadInt32LittleEndian(mark.AsSpan(4))));
            }

            if (stream.ReadByte() >= 0)
            {
                throw new InvalidDataException("the input replay has bytes after its last mark");
            }

            return new InputReplay(header, inputBytes, runs, marks);
        }

        private static void WriteInt32(Stream stream, byte[] buffer, int value)
        {
            BinaryPrimitives.WriteInt32LittleEndian(buffer, value);
            stream.Write(buffer, 0, 4);
        }

        private static int ReadCount(Stream stream, byte[] buffer, string what)
        {
            if (ReplayFile.Fill(stream, buffer, 0, 4) != 4)
            {
                throw new InvalidDataException("the input replay ends before its " + what);
            }

            var value = BinaryPrimitives.ReadInt32LittleEndian(buffer);
            if (value < 0)
            {
                throw new InvalidDataException("the input replay's " + what + " is negative (" + ReplayFile.Text(value) + ")");
            }

            return value;
        }

        private static void WriteText(Stream stream, string value)
        {
            var bytes = _utf8.GetBytes(value);
            var length = new byte[2];
            BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)bytes.Length);
            stream.Write(length, 0, length.Length);
            stream.Write(bytes, 0, bytes.Length);
        }

        private static string ReadText(Stream stream, string what)
        {
            var length = new byte[2];
            if (ReplayFile.Fill(stream, length, 0, 2) != 2)
            {
                throw new InvalidDataException("the input replay header ends before its " + what);
            }

            var count = BinaryPrimitives.ReadUInt16LittleEndian(length);
            if (count > MaxTextLength * 4)
            {
                throw new InvalidDataException(
                    "the input replay's " + what + " is " + ReplayFile.Text(count) + " bytes; at most " + ReplayFile.Text(MaxTextLength * 4) + " are read");
            }

            var bytes = new byte[count];
            if (ReplayFile.Fill(stream, bytes, 0, count) != count)
            {
                throw new InvalidDataException("the input replay header ends inside its " + what);
            }

            try
            {
                return _utf8.GetString(bytes);
            }
            catch (DecoderFallbackException e)
            {
                throw new InvalidDataException("the input replay's " + what + " is not UTF-8", e);
            }
        }
    }
}
