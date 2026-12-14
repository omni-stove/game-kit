using System;

namespace GameKit.Core
{
    // 判定の 1 段。id は表示文の鍵にもなる文字列で、windowMs はノーツの時刻から前後それぞれに取る幅。
    public sealed class JudgeTier
    {
        public const double MaxWindowMs = 1000.0;

        // 引数名は判定幅 JSON の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        public JudgeTier(string id, double windowMs)
        {
            if (!(windowMs > 0.0 && windowMs <= MaxWindowMs))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(windowMs), windowMs, "windowMs must be greater than 0 and at most " + JsonWriter.DoubleText(MaxWindowMs));
            }

            Id = SpecLists.Id(id, nameof(id));
            WindowMs = windowMs;
        }

        public string Id { get; }

        public double WindowMs { get; }

        public double WindowSeconds => WindowMs / 1000.0;
    }
}
