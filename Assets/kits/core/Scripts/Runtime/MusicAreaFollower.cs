using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("GameKit/Music Area Follower")]
    public sealed class MusicAreaFollower : MonoBehaviour
    {
        [SerializeField, Tooltip("いるエリアを調べる相手 (プレイヤー)。空なら Camera.main")]
        private Transform _target;

        [SerializeField, Tooltip("曲を鳴らす MusicPlayback。空ならシーンから探し、無ければここに作って試合中の曲から始める")]
        private MusicPlayback _playback;

        private bool _ownsPlayback;
        private AreaSettler _settler = new AreaSettler();

        public Transform Target
        {
            get => _target;
            set => _target = value;
        }

        public MusicPlayback Playback
        {
            get => _playback;
            set => _playback = value;
        }

        public string AreaId => _settler.Current;

        public void Tick(float deltaSeconds)
        {
            var target = TargetToUse();
            if (target == null)
            {
                return;
            }

            var playback = EnsurePlayback();
            var settleSeconds = 0f;
            // エリアの曲が聞こえていない場面では待たずに追い、試合に入ったときに今いるエリアの曲から始める。
            if (playback.Cue == MusicCue.Match)
            {
                var catalog = playback.Catalog;
                settleSeconds = catalog != null ? catalog.AreaSettleSeconds : MusicCatalog.DefaultAreaSettleSeconds;
            }

            _settler.Tick(MusicAreaZone.AreaAt(target.position, _settler.Current), deltaSeconds, settleSeconds);
            playback.SetArea(_settler.Current);
        }

        // 常駐する MusicPlayback に、離れたシーンのエリアを残さない。
        public void Release()
        {
            _settler = new AreaSettler();
            // 自分と一緒に消える MusicPlayback には触らない。壊している途中の GameObject には音源を足せないため。
            if (_playback != null && !_ownsPlayback && _playback.gameObject != gameObject)
            {
                _playback.SetArea(string.Empty);
            }
        }

        private void OnDisable()
        {
            Release();
        }

        // プレイヤーが動いた後の位置で調べる。止めている間に確定しないよう、timeScale の掛かる時間で数える。
        private void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        private Transform TargetToUse()
        {
            if (_target != null)
            {
                return _target;
            }

            var camera = Camera.main;
            return camera != null ? camera.transform : null;
        }

        private MusicPlayback EnsurePlayback()
        {
            if (_playback == null)
            {
                _playback = FindAnyObjectByType<MusicPlayback>();
            }

            if (_playback == null)
            {
                // 重ねる間の AudioHighPassFilter が、この GameObject のほかの音に掛からないよう分ける。
                var holder = new GameObject("MusicPlayback");
                holder.transform.SetParent(transform, false);
                _playback = holder.AddComponent<MusicPlayback>();
                _ownsPlayback = true;
                _playback.Play(MusicCue.Match);
            }

            return _playback;
        }
    }
}
