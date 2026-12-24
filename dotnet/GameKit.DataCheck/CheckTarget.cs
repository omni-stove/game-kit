using System;

namespace GameKit.DataCheck
{
    public sealed class CheckTarget
    {
        public CheckTarget(Genre genre, string folder)
        {
            if (string.IsNullOrEmpty(folder))
            {
                throw new ArgumentException("the folder must not be empty", nameof(folder));
            }

            Genre = genre ?? throw new ArgumentNullException(nameof(genre));
            Folder = folder;
        }

        public Genre Genre { get; }

        public string Folder { get; }
    }
}
