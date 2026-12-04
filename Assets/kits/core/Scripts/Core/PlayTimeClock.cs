using System;

namespace GameKit.Core
{
    // 経過時間を受け取るのは、Core が Unity の時計に触れず、スローモーションで遅れない unscaled の時間を呼び出し側が選べるようにするため。
    public sealed class PlayTimeClock
    {
        private double _totalSeconds;

        public PlayTimeClock(double startSeconds = 0)
        {
            Restore(startSeconds);
        }

        public double TotalSeconds => _totalSeconds;

        // 一覧情報が int の秒で持つので、切り捨てて int に収める。
        public int WholeSeconds => _totalSeconds >= int.MaxValue ? int.MaxValue : (int)Math.Floor(_totalSeconds);

        public bool IsPaused { get; private set; }

        public void Pause()
        {
            IsPaused = true;
        }

        public void Resume()
        {
            IsPaused = false;
        }

        public void Advance(double elapsedSeconds)
        {
            RequireSeconds(elapsedSeconds, nameof(elapsedSeconds));
            if (IsPaused)
            {
                return;
            }

            _totalSeconds += elapsedSeconds;
        }

        public void Restore(double totalSeconds)
        {
            RequireSeconds(totalSeconds, nameof(totalSeconds));
            _totalSeconds = totalSeconds;
        }

        private static void RequireSeconds(double seconds, string parameterName)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
            {
                throw new ArgumentOutOfRangeException(parameterName, seconds, "seconds must be a finite value of 0 or more");
            }
        }
    }
}
