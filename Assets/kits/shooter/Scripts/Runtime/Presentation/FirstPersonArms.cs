using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ViewmodelPresenter))]
    // 壁よけ (1000) とリロード (1100) が武器を動かし終えたあとに、手を合わせる。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class FirstPersonArms : MonoBehaviour
    {
        public const int ExecutionOrder = 1200;

        public const string LogTag = "[FirstPersonArms]";

        [SerializeField, Tooltip("腕のモデルと握りの設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/FirstPersonArmsSettings。腕のモデルが無ければ何もしない")]
        private FirstPersonArmsSettings _settings;

        private ViewmodelPresenter _presenter;
        private WeaponController _weapons;
        private ViewmodelReloadPose _reload;
        private FirstPersonArmsSettings _built;
        private FirstPersonArmsSettings _loaded;
        private FirstPersonArmsSettings _failed;
        private GameObject _arms;
        private Side _right;
        private Side _left;
        private GameObject _instance;
        private Vector3 _muzzle;
        private Transform _support;
        private Transform _magazine;
        private Vector3 _magazineRest;
        private Vector3 _magazineHold;
        private float _magazineHand;
        private float _handAway;
        private bool _warned;

        public FirstPersonArmsSettings Settings
        {
            get => _settings;
            set
            {
                _settings = value;
                _failed = null;
                DestroyArms();
            }
        }

        public GameObject Arms => _arms;

        private void OnDisable()
        {
            Show(false);
        }

        private void OnDestroy()
        {
            DestroyArms();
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
                _weapons = GetComponentInChildren<WeaponController>(true);
            }

            if (_reload == null)
            {
                _reload = GetComponent<ViewmodelReloadPose>();
            }

            // 毎フレーム Resources を引かないよう、一度解いた結果を持つ。
            if (_settings == null && _loaded == null)
            {
                _loaded = FirstPersonArmsSettings.Load();
            }

            var settings = _settings != null ? _settings : _loaded;
            if (settings != _built && _arms != null)
            {
                DestroyArms();
            }

            var instance = _presenter != null ? _presenter.Instance : null;
            var spec = _weapons != null && _weapons.IsInitialized ? _weapons.Weapon?.Spec : null;
            if (settings == null || instance == null || _presenter.IsHiddenBySight || spec == null
                || !EnsureArms(settings, instance.transform.parent))
            {
                Show(false);
                return;
            }

            if (instance != _instance)
            {
                _instance = instance;
                _magazineHand = 0f;
                _handAway = 0f;
                var muzzle = _presenter.Sockets.Muzzle;
                _muzzle = muzzle != null ? instance.transform.InverseTransformPoint(muzzle.position) : settings.Muzzle;
                _support = _presenter.Sockets.Support;
                BindMagazine(settings, instance.transform);
            }

            var model = instance.transform;
            _right.Pose(_arms.transform, spec.IsMelee ? MeleeGrip(settings, model) : GunGrip(settings, model, -1f), settings);

            var second = _presenter.LeftInstance;
            if (second != null)
            {
                _left.Pose(_arms.transform, GunGrip(settings, second.transform, 1f), settings);
                return;
            }

            // 盾を持つ左手は、キットが動かす盾に隠れる。
            if (spec.IsMelee || _weapons.HeldShield != null)
            {
                _left.Show(false);
                return;
            }

            // 狙いはリロードの中断で 0 へ飛ぶので、手が瞬間移動しないよう寄せる。
            var magazineHand = _reload != null ? _reload.MagazineHand : 0f;
            var handAway = _reload != null ? _reload.HandAway : 0f;
            _magazineHand = WeaponWallClearance.Approach(_magazineHand, magazineHand, settings.HandSharpness, deltaSeconds);
            _handAway = WeaponWallClearance.Approach(_handAway, handAway, settings.HandSharpness, deltaSeconds);
            var handgun = spec.Category == WeaponCategory.Handgun;
            _left.Pose(_arms.transform, ReloadGrip(settings, model, SupportGrip(settings, model, handgun), handgun), settings);
        }

        private void BindMagazine(FirstPersonArmsSettings settings, Transform model)
        {
            _magazine = null;
            if (string.IsNullOrEmpty(settings.MagazinePartName))
            {
                return;
            }

            foreach (var part in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.name == settings.MagazinePartName && part.sharedMesh != null)
                {
                    _magazine = part.transform;
                    _magazineRest = _magazine.localPosition;
                    var bounds = part.sharedMesh.bounds;
                    var center = model.InverseTransformPoint(_magazine.TransformPoint(bounds.center));
                    var size = model.InverseTransformVector(_magazine.TransformVector(bounds.size));

                    // 弾倉の中心より下を持つと、手が弾倉に隠れず握って見える。
                    _magazineHold = center + (Vector3.down * Mathf.Abs(size.y) * 0.25f);
                }
            }
        }

        private bool EnsureArms(FirstPersonArmsSettings settings, Transform pivot)
        {
            if (_arms != null)
            {
                return true;
            }

            // 合わないプレハブを毎フレーム作って壊さないよう、失敗した設定は変わるまで作り直さない。
            var root = pivot != null ? pivot.parent : null;
            if (root == null || settings.ArmsPrefab == null || settings == _failed)
            {
                return false;
            }

            var arms = Instantiate(settings.ArmsPrefab, root, false);
            arms.name = settings.ArmsPrefab.name;
            foreach (var part in arms.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = root.gameObject.layer;
            }

            var animator = arms.GetComponent<Animator>();
            var right = Side.Bind(animator, true, settings.RightRendererName);
            var left = Side.Bind(animator, false, settings.LeftRendererName);
            if (right == null || left == null)
            {
                Destroy(arms);
                _failed = settings;
                if (!_warned)
                {
                    _warned = true;
                    Debug.LogWarning(
                        $"{LogTag} '{settings.ArmsPrefab.name}' needs a humanoid Animator at its root and children named "
                        + $"'{settings.RightRendererName}' and '{settings.LeftRendererName}' with renderers",
                        this);
                }

                return false;
            }

            _arms = arms;
            _built = settings;
            _right = right;
            _left = left;
            return true;
        }

        private void DestroyArms()
        {
            if (_arms != null)
            {
                ViewmodelHandling.DestroyOwned(_arms);
            }

            _arms = null;
            _built = null;
            _right = null;
            _left = null;
            _instance = null;
        }

        private void Show(bool shown)
        {
            _right?.Show(shown);
            _left?.Show(shown);
        }

        private static HandGrip GunGrip(FirstPersonArmsSettings settings, Transform model, float palmSide) => Offset(
            settings,
            model.position,
            model.rotation * Quaternion.Euler(settings.GunGripPitchDegrees, 0f, 0f) * Vector3.forward,
            model.up,
            model.right * palmSide);

        private static HandGrip MeleeGrip(FirstPersonArmsSettings settings, Transform model) => Offset(
            settings, model.position, (0.5f * model.forward) - (0.8f * model.right), model.forward, model.up);

        private HandGrip SupportGrip(FirstPersonArmsSettings settings, Transform model, bool handgun)
        {
            if (handgun)
            {
                return Offset(
                    settings, model.TransformPoint(settings.HandgunSupport), model.forward + (0.4f * model.right), model.up, model.right);
            }

            var support = _support != null
                ? model.InverseTransformPoint(_support.position)
                : new Vector3(0f, _muzzle.y - settings.SupportDropMeters, _muzzle.z * settings.SupportFraction);
            return Offset(
                settings, model.TransformPoint(support), model.forward + (0.7f * model.right), -model.right + (0.4f * model.up), model.up);
        }

        private HandGrip ReloadGrip(FirstPersonArmsSettings settings, Transform model, HandGrip support, bool handgun)
        {
            var longGun = settings.LongGunMagazine;
            var hold = _magazine != null ? _magazineHold
                : handgun ? settings.HandgunMagazine
                : new Vector3(longGun.x, longGun.y, _muzzle.z * longGun.z);
            var magazine = model.TransformPoint(hold);
            var held = Offset(settings, magazine, model.forward + (0.4f * model.right) + (0.5f * model.up), model.up, model.right);
            var away = _arms.transform.rotation * settings.AwayOffset * _handAway;
            if (_magazine != null)
            {
                _magazine.localPosition = _magazineRest + _magazine.parent.InverseTransformVector(away);
            }

            return new HandGrip(
                Vector3.Lerp(support.Position, held.Position + away, _magazineHand),
                Vector3.Slerp(support.Fingers, held.Fingers, _magazineHand),
                Vector3.Slerp(support.Thumb, held.Thumb, _magazineHand));
        }

        private static HandGrip Offset(FirstPersonArmsSettings settings, Vector3 position, Vector3 fingers, Vector3 thumb, Vector3 palm) =>
            new HandGrip(position - (palm * settings.PalmDepthMeters), fingers, thumb);

        private sealed class Side
        {
            private readonly HumanArm _arm;
            private readonly Renderer _renderer;
            private readonly float _sign;
            private readonly Quaternion _upperRest;
            private readonly Quaternion _lowerRest;
            private readonly Quaternion _handRest;

            private Side(HumanArm arm, Renderer renderer, bool right)
            {
                _arm = arm;
                _renderer = renderer;
                _sign = right ? 1f : -1f;
                _upperRest = arm.Upper.localRotation;
                _lowerRest = arm.Lower.localRotation;
                _handRest = arm.Hand.localRotation;
            }

            public static Side Bind(Animator animator, bool right, string rendererName)
            {
                var arm = animator != null ? HumanArm.Bind(animator, right) : null;
                var part = arm != null && !string.IsNullOrEmpty(rendererName) ? animator.transform.Find(rendererName) : null;
                var renderer = part != null ? part.GetComponent<Renderer>() : null;
                return renderer != null ? new Side(arm, renderer, right) : null;
            }

            public void Show(bool shown) => _renderer.enabled = shown;

            public void Pose(Transform view, HandGrip grip, FirstPersonArmsSettings settings)
            {
                Show(true);

                // IK は今の姿勢からの回転を返すので、毎フレーム同じ姿勢から解かないと、ひねりが積み重なる。
                _arm.Upper.localRotation = _upperRest;
                _arm.Lower.localRotation = _lowerRest;
                _arm.Hand.localRotation = _handRest;

                var mirror = new Vector3(_sign, 1f, 1f);
                var shoulder = view.position + (view.rotation * Vector3.Scale(settings.Shoulder, mirror));
                var toWrist = _arm.WristFor(grip) - shoulder;
                var beyond = toWrist.magnitude - _arm.MaxReach;
                if (beyond > 0f)
                {
                    shoulder += toWrist.normalized * beyond;
                }

                _arm.Upper.position = shoulder;
                var pole = shoulder + (view.rotation * Vector3.Scale(settings.Elbow, mirror));
                _arm.Reach(grip, pole, 1f);
            }
        }
    }
}
