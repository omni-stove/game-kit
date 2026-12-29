using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Runtime
{
    // 対決の画面に今見せる物。文は TextLookup で引いた後のもの。証言の部分では Statement、推理の部分では Blanks を使う。
    public sealed class ConfrontationScreen
    {
        public ConfrontationScreen(
            int gauge,
            int gaugeMax,
            bool busy,
            bool isOver,
            string gameOver,
            string speaker,
            string statement,
            int statementIndex,
            int statementCount,
            IReadOnlyList<DeductionRow> blanks,
            string submit,
            int selectedRow)
        {
            Gauge = gauge;
            GaugeMax = gaugeMax;
            Busy = busy;
            IsOver = isOver;
            GameOver = RubyText.BodyOf(gameOver);
            RubySpeaker = RubyText.Parse(speaker);
            Speaker = RubySpeaker.Body;
            RubyStatement = RubyText.Parse(statement);
            Statement = RubyStatement.Body;
            StatementIndex = statementIndex;
            StatementCount = statementCount;
            Blanks = blanks ?? Array.Empty<DeductionRow>();
            Submit = RubyText.BodyOf(submit);
            SelectedRow = selectedRow;
        }

        public int Gauge { get; }

        public int GaugeMax { get; }

        // 揺さぶり・正解・間違いのスクリプトを流している間は true。証言と空欄を隠すのに使う。
        public bool Busy { get; }

        public bool IsOver { get; }

        // ゲージが尽きたときに出す文
        public string GameOver { get; }

        public bool IsDeduction => Blanks.Count > 0;

        // ルビの記法を除いた名前。空なら話し手を出さない。
        public string Speaker { get; }

        public RubyText RubySpeaker { get; }

        // ルビの記法を除いた文
        public string Statement { get; }

        public RubyText RubyStatement { get; }

        // 今の文が証言の何番目か (0 から)
        public int StatementIndex { get; }

        public int StatementCount { get; }

        public IReadOnlyList<DeductionRow> Blanks { get; }

        // 答えを出す項目の文。Blanks の後ろに 1 行として並べる。
        public string Submit { get; }

        // Blanks の中の番号。Blanks.Count なら答えを出す項目を指している。
        public int SelectedRow { get; }
    }
}
