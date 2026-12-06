using System;

namespace Action3D.Core
{
    internal static class Ids
    {
        public static string Required(string id, string paramName)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException(paramName + " must not be empty", paramName);
            }

            return id.Trim();
        }
    }
}
