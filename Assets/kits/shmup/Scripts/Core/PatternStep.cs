using System;
using GameKit.Core;

namespace Shmup.Core
{
    // 合成 (Sequence) の 1 段。引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class PatternStep
    {
        public PatternStep(string patternId, float delay)
        {
            PatternId = SpecGuard.ReferenceId(patternId);
            if (PatternId.Length == 0)
            {
                throw new ArgumentException("patternId must not be empty", nameof(patternId));
            }

            Delay = SpecGuard.NonNegativeFinite(delay, nameof(delay));
        }

        public string PatternId { get; }

        public float Delay { get; }
    }
}
