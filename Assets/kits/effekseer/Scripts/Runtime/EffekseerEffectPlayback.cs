using System;
using GameKit.Runtime;
using UnityEngine;
using Efk = global::Effekseer;

namespace GameKit.Effekseer
{
    // Effekseer のハンドルは場所を自分で追わないので、置き場所の GameObject を作って毎フレーム写し、親に付けたときも一緒に動かす。
    [DisallowMultipleComponent]
    public sealed class EffekseerEffectPlayback : MonoBehaviour, IEffectHandle
    {
        public readonly struct Settings
        {
            public Settings(float speed, float scale, Color color, float maxLifetime)
            {
                Speed = Mathf.Max(0f, speed);
                Scale = Mathf.Max(0f, scale);
                Color = color;
                MaxLifetime = Mathf.Max(0f, maxLifetime);
            }

            public float Speed { get; }

            public float Scale { get; }

            public Color Color { get; }

            public float MaxLifetime { get; }
        }

        private Efk.EffekseerHandle _handle;
        private Settings _settings;
        private float _age;
        private bool _stopping;
        private bool _finished;

        // 消えた後も呼び手がハンドルを持ち続けるので、Unity の == null で破棄も終わりとみなす。
        public bool IsFinished => _finished || this == null;

        public bool IsStopping => _stopping;

        public float Age => _age;

        public Settings Applied => _settings;

        public static EffekseerEffectPlayback Spawn(Efk.EffekseerEffectAsset effect, Vector3 worldPosition, Quaternion worldRotation, Transform parent, Settings settings)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            var anchor = new GameObject(effect.name);
            anchor.transform.SetPositionAndRotation(worldPosition, worldRotation);
            anchor.transform.SetParent(parent, true);
            var playback = anchor.AddComponent<EffekseerEffectPlayback>();
            playback._settings = settings;
            playback._handle = Efk.EffekseerSystem.PlayEffect(effect, worldPosition);
            playback._handle.speed = settings.Speed;
            playback._handle.SetAllColor(settings.Color);
            playback.FollowAnchor();
            return playback;
        }

        public void Stop(bool immediate)
        {
            if (IsFinished)
            {
                return;
            }

            if (immediate || !_handle.exists)
            {
                End();
                return;
            }

            if (_stopping)
            {
                return;
            }

            // StopRoot は新しく出すのだけを止め、出ている粒は寿命まで見せる。
            _stopping = true;
            _handle.StopRoot();
        }

        // Update の外から進められるようにしたのは、Edit Mode では Update が呼ばれず、終わり方を確かめられないため。
        public void Tick(float deltaTime)
        {
            if (IsFinished)
            {
                return;
            }

            _age += Mathf.Max(0f, deltaTime);
            if ((_settings.MaxLifetime > 0f && _age >= _settings.MaxLifetime) || !_handle.exists)
            {
                End();
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        // 親が Update で動いた後の場所を写すため、LateUpdate で追う。
        private void LateUpdate()
        {
            if (!IsFinished)
            {
                FollowAnchor();
            }
        }

        private void OnDestroy()
        {
            // 親ごと消されたときに、場所を追う者のいないエフェクトが画面に残らないよう、ここで消す。
            if (!_finished && _handle.exists)
            {
                _handle.Stop();
            }

            _finished = true;
        }

        private void FollowAnchor()
        {
            if (!_handle.exists)
            {
                return;
            }

            var anchor = transform;
            _handle.SetLocation(anchor.position);
            _handle.SetRotation(anchor.rotation);
            _handle.SetScale(anchor.lossyScale * _settings.Scale);
        }

        private void End()
        {
            if (_finished)
            {
                return;
            }

            _finished = true;
            if (_handle.exists)
            {
                _handle.Stop();
            }

            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }
    }
}
