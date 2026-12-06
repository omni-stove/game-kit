using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // UnityEngine.Microphone で録り続け、新しく届いた音を 16 kHz のモノラルにして渡す。
    public sealed class VoiceMicrophone : IDisposable
    {
        // 録る AudioClip は輪のように上書きされる。フレームが一時止まっても読む前に上書きされないよう、数秒持つ。
        private const int _loopSeconds = 4;

        // 1 度に読む量を決めておき、毎フレーム配列を作らない。読み残しは次のフレームに回す。
        private const int _chunkFrames = 512;

        private AudioClip _clip;
        private VoiceResampler _resampler;
        private float[] _chunk;
        private int _read;

        // 選べるマイクの名前。設定の画面はこれを並べ、空文字 (既定のマイク) を先に足して選ばせる。
        public static IReadOnlyList<string> Devices
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return Array.Empty<string>();
#else
                return Microphone.devices ?? Array.Empty<string>();
#endif
            }
        }

        public bool IsOpen => _clip != null;

        // 開いたマイクの名前。既定のマイクなら null。
        public string Device { get; private set; }

        public int SampleRate { get; private set; }

        public int Channels { get; private set; }

        // 開けなかった・途中で止まった理由。開いている間は null。
        public string Failure { get; private set; }

        // device が空か、つながっていない名前なら既定のマイクを開く。つながっていなかったかは notFound で返す。
        public bool Open(string device, out bool notFound)
        {
            Close();
            notFound = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            Failure = "microphones are not supported on WebGL";
            return false;
#else
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                Failure = "microphone permission is not granted";
                return false;
            }

            var devices = Devices;
            if (devices.Count == 0)
            {
                Failure = "no microphone is connected";
                return false;
            }

            string chosen = null;
            if (!string.IsNullOrEmpty(device))
            {
                foreach (var name in devices)
                {
                    if (string.Equals(name, device, StringComparison.Ordinal))
                    {
                        chosen = name;
                    }
                }

                notFound = chosen == null;
            }

            Microphone.GetDeviceCaps(chosen, out var minRate, out var maxRate);
            var rate = ChooseRate(minRate, maxRate);
            AudioClip clip;
            try
            {
                clip = Microphone.Start(chosen, true, _loopSeconds, rate);
            }
            catch (Exception e)
            {
                // 端末が他のアプリに取られているときなどに投げる。声の入力が無くてもゲームは続ける。
                Failure = e.GetType().Name + ": " + e.Message;
                return false;
            }

            if (clip == null)
            {
                Failure = "Microphone.Start returned no clip";
                return false;
            }

            _clip = clip;
            Device = chosen;
            SampleRate = clip.frequency;
            Channels = Math.Max(1, clip.channels);
            _resampler = new VoiceResampler(SampleRate, Channels);
            _chunk = new float[_chunkFrames * Channels];
            _read = 0;
            Failure = null;
            return true;
#endif
        }

        // 新しく届いた音を output の後ろに足す。マイクが抜けたなどで止まったら false を返して閉じる。
        public bool Pump(List<float> output)
        {
            if (output == null)
            {
                throw new ArgumentNullException(nameof(output));
            }

            if (_clip == null)
            {
                return false;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            return false;
#else
            if (!Microphone.IsRecording(Device))
            {
                Close();
                Failure = "the microphone stopped recording";
                return false;
            }

            var position = Microphone.GetPosition(Device);
            var length = _clip.samples;
            var available = position - _read;
            if (available < 0)
            {
                available += length;
            }

            while (available >= _chunkFrames)
            {
                // 輪の終わりをまたぐ読みは GetData が頭に戻って続けて読む。
                _clip.GetData(_chunk, _read);
                _resampler.Convert(_chunk, _chunkFrames, output);
                _read = (_read + _chunkFrames) % length;
                available -= _chunkFrames;
            }

            return true;
#endif
        }

        public void Close()
        {
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if (_clip != null)
            {
                Microphone.End(Device);
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(_clip);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(_clip);
                }
            }
#endif
            _clip = null;
            _resampler = null;
            _chunk = null;
            Device = null;
            SampleRate = 0;
            Channels = 0;
        }

        public void Dispose()
        {
            Close();
        }

        // 0 と 0 は「どの周波数でも録れる」。認識に渡す 16 kHz で録れるならそれにし、変える手間と劣化を減らす。
        internal static int ChooseRate(int minRate, int maxRate)
        {
            if (minRate == 0 && maxRate == 0)
            {
                return VoiceUtterance.SampleRate;
            }

            return Math.Max(minRate, Math.Min(maxRate, VoiceUtterance.SampleRate));
        }
    }
}
