using System;

namespace GameKit.Runtime
{
    // シューターの PresentationCatalogException は GameKit.Runtime から見えないので、core のカタログの検査はこれを投げる。
    public sealed class CatalogValidationException : Exception
    {
        public CatalogValidationException(string message)
            : base(message)
        {
        }

        public CatalogValidationException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
