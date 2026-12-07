using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ViewmodelPresenter))]
    // ViewmodelPresenter が LateUpdate で武器の位置を置き直したあとに寄せる。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class ViewmodelWallClearance : MonoBehaviour
    {
        public const int ExecutionOrder = 1000;

        private const int MaxHits = 16;

        [SerializeField, Tooltip("一人称の武器の動きの設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/ViewmodelHandlingSettings、それも無ければ既定値")]
        private ViewmodelHandlingSettings _settings;

        private readonly RaycastHit[] _hits = new RaycastHit[MaxHits];
        private ViewmodelHandlingSettings _owned;
        private ViewmodelHandlingSettings _resolved;
        private ViewmodelPresenter _presenter;
        private GameObject _instance;
        private float _pull;
        private float _tilt;

        public ViewmodelHandlingSettings Settings
        {
            get => _settings;
            set => _settings = value;
        }

        public float PullMeters => _pull;

        public float TiltDegrees => _tilt;

        private void OnDestroy()
        {
            UnityObjects.DestroySafely(_owned);
        }

        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            if (_presenter == null)
            {
                _presenter = GetComponent<ViewmodelPresenter>();
            }

            var instance = _presenter != null ? _presenter.Instance : null;
            if (instance != _instance)
            {
                // 持ち替えた武器は前の武器の引きを受け継がず、構えた位置から測り直す。
                _instance = instance;
                _pull = 0f;
                _tilt = 0f;
            }

            if (instance == null)
            {
                return;
            }

            var model = instance.transform;
            var pivot = model.parent;
            var tip = _presenter.Sockets.Muzzle;
            if (pivot == null || tip == null)
            {
                return;
            }

            var settings = ViewmodelHandling.Resolve(_settings, ref _resolved, ref _owned);

            // 位置はキットが毎フレーム置き直すが、向きは出したときにしか置かないので、測る前に構えた向きへ戻す。
            // 二丁持ちは PlaceHand が毎フレーム反動の回転をモデルへ置くので、戻さずにその回転へ傾きを掛ける。
            var dual = _presenter.LeftInstance != null;
            if (!dual)
            {
                model.localRotation = Quaternion.identity;
            }

            var eye = pivot.parent != null ? pivot.parent.position : pivot.position;
            var grip = model.position;
            var tipPoint = tip.position;
            var target = WeaponWallClearance.Resolve(
                Penetration(settings, eye, tipPoint), Vector3.Distance(grip, tipPoint), settings.WallMaxPullMeters, settings.WallMaxTiltDegrees);

            _pull = WeaponWallClearance.Approach(_pull, target.PullMeters, settings.WallSharpness, deltaSeconds);
            _tilt = WeaponWallClearance.Approach(_tilt, target.TiltDegrees, settings.WallSharpness, deltaSeconds);
            if (_pull <= 0f && _tilt <= 0f)
            {
                return;
            }

            var back = pivot.InverseTransformDirection(grip - tipPoint);
            if (back.sqrMagnitude > 0f)
            {
                model.localPosition += back.normalized * _pull;
            }

            model.localRotation = Quaternion.Euler(-_tilt, 0f, 0f) * (dual ? model.localRotation : Quaternion.identity);
        }

        private float Penetration(ViewmodelHandlingSettings settings, Vector3 eye, Vector3 tipPoint)
        {
            var toTip = tipPoint - eye;
            var length = toTip.magnitude;
            if (length <= 0f)
            {
                return 0f;
            }

            var skin = settings.WallSkinMeters;
            var count = Physics.SphereCastNonAlloc(
                eye, settings.WallProbeRadius, toTip / length, _hits, length + skin, settings.WallLayers, QueryTriggerInteraction.Ignore);
            var nearest = float.PositiveInfinity;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];

                // 敵や味方の体で引くと、近接で斬りつけるたびに武器が縮んで見える。引くのは動かない地形だけ。
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<SideMember>() != null)
                {
                    continue;
                }

                nearest = Mathf.Min(nearest, hit.distance);
            }

            return float.IsPositiveInfinity(nearest) ? 0f : Mathf.Max(0f, length + skin - nearest);
        }
    }
}
