using System;

namespace Adv.Core
{
    // 段階の検査が同じ断り方 (段階の Id を添え、誤った項目名を ParamName に入れた ArgumentException) をそろえるために置く。
    // ParamName の項目名から ChapterJson が JSON の中の場所を示す。
    public sealed class StageCheck
    {
        public StageCheck(StageSpec stage, CaseCatalog catalog)
        {
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public StageSpec Stage { get; }

        public CaseCatalog Catalog { get; }

        public T Data<T>()
            where T : class
        {
            return Stage.Data as T
                ?? throw Fail(null, "holds " + (Stage.Data == null ? "no data" : Stage.Data.GetType().Name) + " instead of " + typeof(T).Name);
        }

        // item は段階の項目名。null なら段階そのものの誤りとして示す。
        public ArgumentException Fail(string item, string problem)
        {
            return new ArgumentException("stage '" + Stage.Id + "' (" + Stage.Type + ") " + problem, item);
        }
    }
}
