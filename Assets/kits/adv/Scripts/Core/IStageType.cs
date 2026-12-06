using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 調査・対決のように遊び方の違う段階を、ゲームやほかの部品が Id で足せるよう、段階の種類をこの口で受け取る。
    public interface IStageType
    {
        string Id { get; }

        // JSON の段階に書ける項目のうち、ChapterJson が読む id と type を除いたもの
        IReadOnlyList<string> ItemNames { get; }

        // 誤りは ServerDataJson.Fields の断り方か、項目名を ParamName にした ArgumentException で知らせる。
        object Read(ServerDataJson.Fields fields);

        // 遊んでいる途中で止まらないよう、読み込みのときに中身の型と人物・証拠品・スクリプトへの参照を確かめる。
        // 誤りは check.Fail で断る。
        void Check(StageCheck check);

        // 作るだけで始めない。ゲームが StageStarted で表示をつないでから CaseProgress が Start を呼ぶ。
        // position は保存から戻すときの段階の中の位置で、新しく始めるときは 0。
        IStageRun Begin(StageSpec stage, CaseProgress progress, int position);
    }
}
