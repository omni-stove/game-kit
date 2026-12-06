using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class DeductionSpec
    {
        public DeductionSpec(IReadOnlyList<DeductionBlank> blanks)
        {
            if (blanks == null)
            {
                throw new ArgumentNullException(nameof(blanks));
            }

            if (blanks.Count == 0)
            {
                throw new ArgumentException("blanks must have at least one blank", nameof(blanks));
            }

            Blanks = Array.AsReadOnly(SpecLists.UniqueById(blanks, b => b.Id, nameof(blanks)));
        }

        // 書いた順に埋める。
        public IReadOnlyList<DeductionBlank> Blanks { get; }
    }
}
