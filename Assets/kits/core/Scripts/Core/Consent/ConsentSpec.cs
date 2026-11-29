using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class ConsentSpec
    {
        public ConsentSpec(IEnumerable<ConsentDocument> documents)
        {
            if (documents == null)
            {
                throw new ArgumentNullException(nameof(documents));
            }

            var list = new List<ConsentDocument>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var document in documents)
            {
                if (document == null)
                {
                    throw new ArgumentException("consent documents must not contain null", nameof(documents));
                }

                if (!ids.Add(document.Id))
                {
                    throw new ArgumentException($"id '{document.Id}' is used by more than one consent document", nameof(documents));
                }

                list.Add(document);
            }

            Documents = list.AsReadOnly();
        }

        public static ConsentSpec Empty { get; } = new ConsentSpec(Array.Empty<ConsentDocument>());

        public IReadOnlyList<ConsentDocument> Documents { get; }

        public ConsentDocument Find(string id)
        {
            foreach (var document in Documents)
            {
                if (string.Equals(document.Id, id, StringComparison.Ordinal))
                {
                    return document;
                }
            }

            return null;
        }

        public ConsentDocument Require(string id)
        {
            var document = Find(id);
            if (document != null)
            {
                return document;
            }

            var known = new List<string>();
            foreach (var each in Documents)
            {
                known.Add(each.Id);
            }

            throw new ArgumentException(
                $"no consent document has id '{id}'; known ids are {(known.Count == 0 ? "(none)" : string.Join(", ", known))}", nameof(id));
        }
    }
}
