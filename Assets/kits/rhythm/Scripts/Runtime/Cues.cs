using System;
using GameKit.Core;
using Rhythm.Core;

namespace Rhythm.Runtime
{
    // 叩いた音と判定の音を、どの出来事でもここから sounds.json のキーで鳴らす。曲の AudioSource で鳴らさないのは、SongClock が曲の音を止めたり位置を替えたりするため。
    // 鳴らし方を関数で受けるのは、テストで音を鳴らさずにどのキーを鳴らしたかを拾うため。ブートストラップは KitHost の SoundPlayer の Play を渡す。
    public sealed class Cues : IDisposable
    {
        private readonly Func<string, bool> _play;
        private Game _game;
        private Controls _controls;

        public Cues(Func<string, bool> play)
        {
            _play = play ?? throw new ArgumentNullException(nameof(play));
        }

        // 鳴らそうとしたキー。間引きやクリップが無くて鳴らなかったときも届く。
        public event Action<string> Cued;

        public string LastKey { get; private set; }

        // 判定の音を鳴らす Game を替える。null なら鳴らすのをやめる。
        public void Watch(Game game)
        {
            if (_game != null)
            {
                _game.Judged -= OnJudged;
            }

            _game = game;
            if (_game != null)
            {
                _game.Judged += OnJudged;
            }
        }

        // 叩いた音を鳴らす Controls を替える。null なら鳴らすのをやめる。
        public void Listen(Controls controls)
        {
            if (_controls != null)
            {
                _controls.Fed -= OnFed;
            }

            _controls = controls;
            if (_controls != null)
            {
                _controls.Fed += OnFed;
            }
        }

        public bool PlayHit()
        {
            return Play(SoundKeys.Hit);
        }

        public bool PlayJudged(Judgment judgment)
        {
            return Play(KeyOf(judgment.Result));
        }

        public static string KeyOf(JudgeResult result)
        {
            return result.IsMiss ? SoundKeys.Miss : SoundKeys.Judge(result.TierId);
        }

        public void Dispose()
        {
            Watch(null);
            Listen(null);
        }

        private void OnFed(LaneInput input)
        {
            if (input.IsPress)
            {
                PlayHit();
            }
        }

        private void OnJudged(Judgment judgment)
        {
            PlayJudged(judgment);
        }

        private bool Play(string key)
        {
            LastKey = key;
            Cued?.Invoke(key);
            return _play(key);
        }
    }
}
