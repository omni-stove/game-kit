using System;
using Rhythm.Core;
using UnityEngine;

namespace Rhythm.Runtime
{
    // Game の判定と終わりを [Rhythm] の行で Debug.Log に出す。叩きのずれを Console で追えるようにするため。
    public sealed class JudgmentLog : IDisposable
    {
        private readonly Action<string> _write;
        private Game _game;

        // 出し先を渡せるのは、テストで出した行を拾うため。null なら Debug.Log に出す。
        public JudgmentLog(Game game, Action<string> write = null)
        {
            _write = write ?? (line => Debug.Log(line));
            Watch(game ?? throw new ArgumentNullException(nameof(game)));
        }

        public void Watch(Game game)
        {
            Unwatch();
            _game = game;
            if (_game != null)
            {
                _game.Judged += OnJudged;
                _game.Ended += OnEnded;
            }
        }

        public void Dispose()
        {
            Unwatch();
        }

        private void Unwatch()
        {
            if (_game != null)
            {
                _game.Judged -= OnJudged;
                _game.Ended -= OnEnded;
                _game = null;
            }
        }

        private void OnJudged(Judgment judgment)
        {
            _write(Log.Judged(judgment));
        }

        private void OnEnded(Outcome outcome)
        {
            _write(Log.Ended(outcome, _game.Score, _game.MaxCombo, _game.Misses));
        }
    }
}
