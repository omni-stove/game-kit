using System;
using System.Collections.Generic;

namespace GameKit.DataCheck
{
    // 1 つのキットの JSON の読み方。読むのは各キットの Core の読み手で、ここには Play が読み手に渡すファイルの組み合わせだけを置く。
    public abstract class Genre
    {
        protected Genre(string name, string resourceFolder, string tag, IReadOnlyList<string> files, IReadOnlyList<string> uncheckedFiles)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("the genre name must not be empty", nameof(name));
            }

            if (string.IsNullOrEmpty(resourceFolder))
            {
                throw new ArgumentException("the kit's Resources folder must not be empty", nameof(resourceFolder));
            }

            Name = name;
            ResourceFolder = resourceFolder;
            Tag = tag ?? throw new ArgumentNullException(nameof(tag));
            Files = files ?? throw new ArgumentNullException(nameof(files));
            UncheckedFiles = uncheckedFiles ?? throw new ArgumentNullException(nameof(uncheckedFiles));
        }

        // キットのフォルダの名前 (Assets/kits/<Name>)。
        public string Name { get; }

        // キットの JSON を置く Resources の下のフォルダ (Resources/<ResourceFolder>)。
        public string ResourceFolder { get; }

        // 読み手が problems の行の頭に付ける印 ([TopDown] など)。
        public string Tag { get; }

        // 読み手で調べる、フォルダの直下のファイル (拡張子を除く)。
        public IReadOnlyList<string> Files { get; }

        // Play では読むが、読み手が Unity の中にしか無く調べないファイル。
        public IReadOnlyList<string> UncheckedFiles { get; }

        // 読み手が止めずに既定値へ戻した誤りは problems に 1 行ずつ残る。例外で断る読み手は、その例外の文を problems に足す。
        public abstract void Read(DataFolder folder, ICollection<string> problems);
    }
}
