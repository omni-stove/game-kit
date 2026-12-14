using System;
using Rhythm.Core;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 叩いた音と判定の音を、曲と別の AudioSource で重ねて鳴らす。曲の AudioSource で鳴らさないのは、SongClock が曲の音を止めたり位置を替えたりするため。
    public sealed class Cues : IDisposable
    {
        private readonly AudioSource _source;
        private readonly Sounds _sounds;
        private Game _game;
        private Controls _controls;

        public Cues(AudioSource source, Sounds sounds)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            _source = source;
            _sounds = sounds ?? new Sounds();
        }

        public Sounds Sounds => _sounds;

        // 最後に鳴らした (鳴らそうとした) 音。空の欄では鳴らさないので null のまま変えない。
        public AudioClip LastPlayed { get; private set; }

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

        public void PlayHit()
        {
            Play(_sounds.Hit.Asset);
        }

        public void PlayJudged(Judgment judgment)
        {
            Play(_sounds.Judge(judgment.Result));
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

        private void Play(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            LastPlayed = clip;
            if (_source != null)
            {
                _source.PlayOneShot(clip);
            }
        }
    }
}
