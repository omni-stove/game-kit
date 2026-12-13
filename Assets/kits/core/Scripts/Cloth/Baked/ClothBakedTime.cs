using System;

namespace GameKit.Cloth
{
    public static class ClothBakedTime
    {
        // ループするときは最後のフレームから始めのフレームへ戻る 1 コマ分も流すので、ループしないときより 1 コマ長い。
        public static double Duration(float frameRate, int frameCount, bool loop)
        {
            CheckClip(frameRate, frameCount);
            return (loop ? frameCount : frameCount - 1) / (double)frameRate;
        }

        public static ClothBakedFrame Sample(double clipTime, float frameRate, int frameCount, bool loop)
        {
            CheckClip(frameRate, frameCount);
            if (double.IsNaN(clipTime) || double.IsInfinity(clipTime))
            {
                throw new ArgumentOutOfRangeException(nameof(clipTime), clipTime, "must be finite");
            }

            if (frameCount == 1)
            {
                return new ClothBakedFrame(0, 0, 0f);
            }

            var position = clipTime * frameRate;
            if (loop)
            {
                position -= Math.Floor(position / frameCount) * frameCount;
                // 負の時刻をごく小さい値で割り戻すと丸めで frameCount ちょうどになり、範囲の外の番号を返すので始めへ戻す。
                if (position >= frameCount)
                {
                    position = 0d;
                }

                var from = (int)Math.Floor(position);
                return new ClothBakedFrame(from, (from + 1) % frameCount, (float)(position - from));
            }

            var last = frameCount - 1;
            position = Math.Max(0d, Math.Min(position, last));
            var start = Math.Min((int)Math.Floor(position), last);
            if (start == last)
            {
                return new ClothBakedFrame(last, last, 0f);
            }

            return new ClothBakedFrame(start, start + 1, (float)(position - start));
        }

        public static ClothBakedFrame Evaluate(double elapsed, float speed, float frameRate, int frameCount, bool loop)
        {
            return Sample(ClipTime(elapsed, speed, frameRate, frameCount, loop), frameRate, frameCount, loop);
        }

        // ループしない逆再生は始めの姿勢で止まったままにならないよう、終わりから流し始める。
        public static double ClipTime(double elapsed, float speed, float frameRate, int frameCount, bool loop)
        {
            if (!(elapsed >= 0d) || double.IsInfinity(elapsed))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, "must be finite and not negative");
            }

            if (float.IsNaN(speed) || float.IsInfinity(speed))
            {
                throw new ArgumentOutOfRangeException(nameof(speed), speed, "must be finite");
            }

            CheckClip(frameRate, frameCount);
            var clipTime = elapsed * speed;
            if (!loop && speed < 0f)
            {
                clipTime += Duration(frameRate, frameCount, false);
            }

            return clipTime;
        }

        public static ClothBakedFrame Evaluate(double elapsed, ClothPlaybackSpec playback, ClothBakedClip clip)
        {
            CheckArguments(playback, clip);
            return Evaluate(elapsed, playback.Speed, clip.FrameRate, clip.FrameCount, playback.Loop);
        }

        public static double ClipTime(double elapsed, ClothPlaybackSpec playback, ClothBakedClip clip)
        {
            CheckArguments(playback, clip);
            return ClipTime(elapsed, playback.Speed, clip.FrameRate, clip.FrameCount, playback.Loop);
        }

        private static void CheckArguments(ClothPlaybackSpec playback, ClothBakedClip clip)
        {
            if (playback == null)
            {
                throw new ArgumentNullException(nameof(playback));
            }

            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }
        }

        private static void CheckClip(float frameRate, int frameCount)
        {
            if (!(frameRate > 0f) || float.IsInfinity(frameRate))
            {
                throw new ArgumentOutOfRangeException(nameof(frameRate), frameRate, "must be finite and positive");
            }

            if (frameCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(frameCount), frameCount, "must be at least 1");
            }
        }
    }
}
