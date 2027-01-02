using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    // 確認ダイアログに今見せる物。文は表で引いた後のもの。
    public sealed class ConfirmDialogState
    {
        public ConfirmDialogState(string question, string yes, string no, ConfirmAnswer selected, bool acceptsInput = true)
        {
            // 問いは話者名と同じキーの名前を含むことがあるので、ルビを出さないここで記法を除く。
            Question = RubyText.BodyOf(question);
            Yes = RubyText.BodyOf(yes);
            No = RubyText.BodyOf(no);
            Selected = selected;
            AcceptsInput = acceptsInput;
        }

        public string Question { get; }

        public string Yes { get; }

        public string No { get; }

        public ConfirmAnswer Selected { get; }

        // false なら上に別の画面が積まれていて、答えを受け付けない。
        public bool AcceptsInput { get; }

        public string TextOf(ConfirmAnswer answer)
        {
            return answer == ConfirmAnswer.No ? No : Yes;
        }

        // 要求の文言キーを text で引く。表が無ければ TextLookup と同じくキーをそのまま出す。
        public static ConfirmDialogState Look(TextLookup text, ConfirmRequest request, ConfirmAnswer selected, bool acceptsInput = true)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            return new ConfirmDialogState(text.Get(request.QuestionKey), text.Get(request.YesKey), text.Get(request.NoKey), selected, acceptsInput);
        }
    }
}
