using System;

namespace Rhythm.Core
{
    // 別々の JSON から読んだ遊びの値と曲の一覧を 1 つにまとめる。譜面は曲を選んでから ChartId で読むので、ここには持たない。
    public sealed class Content
    {
        public Content(Spec spec, SongCatalog songs)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Songs = songs ?? throw new ArgumentNullException(nameof(songs));
        }

        public static Content Default { get; } = new Content(Spec.Default, SongCatalog.Default);

        public Spec Spec { get; }

        public SongCatalog Songs { get; }
    }
}
