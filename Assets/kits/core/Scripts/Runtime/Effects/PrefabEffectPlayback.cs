using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // プレハブの複製が自分で終わりを見て消えるようにしたのは、出した側が先に消えても残った粒を最後まで見せるため。
    [DisallowMultipleComponent]
    public sealed class PrefabEffectPlayback : MonoBehaviour, IEffectHandle
    {
        private ParticleSystem[] _particles = Array.Empty<ParticleSystem>();
        private TrailRenderer[] _trails = Array.Empty<TrailRenderer>();
        private float _maxLifetime;
        private float _age;
        private float _stoppedFor;
        private float _trailFade;
        private bool _stopping;
        private bool _finished;

        // 消えた後も呼び手がハンドルを持ち続けるので、Unity の == null で破棄も終わりとみなす。
        public bool IsFinished => _finished || this == null;

        public bool IsStopping => _stopping;

        public float Age => _age;

        public float MaxLifetime => _maxLifetime;

        public static PrefabEffectPlayback Attach(GameObject instance, float maxLifetime)
        {
            if (instance == null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            var playback = instance.GetComponent<PrefabEffectPlayback>();
            if (playback == null)
            {
                playback = instance.AddComponent<PrefabEffectPlayback>();
            }

            // 粒の再生は各 ParticleSystem の playOnAwake に任せる。ここで Play を呼ぶと、親から起こされるはずの sub emitter まで勝手に出てしまう。
            playback._particles = instance.GetComponentsInChildren<ParticleSystem>(true);
            playback._trails = instance.GetComponentsInChildren<TrailRenderer>(true);
            playback._maxLifetime = Mathf.Max(0f, maxLifetime);
            playback._age = 0f;
            playback._stoppedFor = 0f;
            playback._stopping = false;
            playback._finished = false;
            return playback;
        }

        public void Stop(bool immediate)
        {
            if (IsFinished)
            {
                return;
            }

            if (immediate || (_particles.Length == 0 && _trails.Length == 0))
            {
                End();
                return;
            }

            if (_stopping)
            {
                return;
            }

            _stopping = true;
            _stoppedFor = 0f;
            _trailFade = 0f;
            foreach (var particles in _particles)
            {
                if (particles != null)
                {
                    particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            foreach (var trail in _trails)
            {
                if (trail != null)
                {
                    trail.emitting = false;
                    _trailFade = Mathf.Max(_trailFade, trail.time);
                }
            }
        }

        // Update の外から進められるようにしたのは、Edit Mode では Update が呼ばれず、終わり方を確かめられないため。
        public void Tick(float deltaTime)
        {
            if (IsFinished)
            {
                return;
            }

            var step = Mathf.Max(0f, deltaTime);
            _age += step;
            if (_stopping)
            {
                _stoppedFor += step;
            }

            if (ShouldEnd())
            {
                End();
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            _finished = true;
        }

        private bool ShouldEnd()
        {
            if (_maxLifetime > 0f && _age >= _maxLifetime)
            {
                return true;
            }

            foreach (var particles in _particles)
            {
                if (particles != null && particles.IsAlive(false))
                {
                    return false;
                }
            }

            // 線は出し続けている間は終わりが来ないので、止めた後に線の長さ (time) だけ待ってから消す。
            if (HasLiveTrail())
            {
                return _stopping && _stoppedFor >= _trailFade;
            }

            return HasLiveParticleSystem() || _stopping;
        }

        private bool HasLiveTrail()
        {
            foreach (var trail in _trails)
            {
                if (trail != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasLiveParticleSystem()
        {
            foreach (var particles in _particles)
            {
                if (particles != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void End()
        {
            _finished = true;
            // Edit Mode では Destroy が使えず、テストやエディタ上の再生で複製が残ってしまうため。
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
