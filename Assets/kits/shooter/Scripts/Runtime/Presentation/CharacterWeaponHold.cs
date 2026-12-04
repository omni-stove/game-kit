using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterAnimator))]
    // CharacterAnimator (120) がリグを置き、足を合わせ、ゲームの段差の部品が体を動かしたあとに腕を曲げる。
    [DefaultExecutionOrder(130)]
    public sealed partial class CharacterWeaponHold : MonoBehaviour
    {
        public const string LogTag = "[CharacterWeaponHold]";

        public const string ModelRootName = "HeldWeapon";

        [SerializeField, Tooltip("持ち方の設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/CharacterWeaponHoldSettings、それも無ければ既定値")]
        private CharacterWeaponHoldSettings _settings;

        private readonly BoneTurns _bent = new BoneTurns();
        private readonly HumanSway _sway = new HumanSway();
        private CharacterWeaponHoldSettings _resolved;
        private CharacterWeaponHoldSettings _ownedSettings;
        private CharacterAnimator _character;
        private PlayerMockBody _mock;
        private EnemyAgent _enemy;
        private CharacterHandContact _contact;
        private EnemyWeaponView _enemyView;
        private ViewmodelCatalog _catalog;
        private bool _catalogResolved;
        private ICharacterVisualLift _lift;
        private Animator _boundAnimator;
        private AnimatorCullingMode _originalCulling;
        private Animator _cullingChanged;
        private List<Transform> _torso = new List<Transform>();
        private Transform _head;
        private HumanArm _right;
        private HumanArm _left;
        private Transform _model;
        private Renderer[] _modelRenderers = Array.Empty<Renderer>();
        private string _weaponId;
        private WeaponSpec _spec;
        private WeaponHoldPose _pose;
        private Vector3 _muzzle;
        private Vector3 _sight;
        private Vector3? _supportSocket;
        private float _weight;
        private float _pitch;
        private float _raised;
        private float _swayWeight;
        private Quaternion _elbowTilt = Quaternion.identity;

        public Transform Model => _model;

        public float Weight => _weight;

        // 二丁持ちの左手は部品が曲げないが、武器で塞がっている。
        public bool HoldsWithLeftHand => _weight > 0f && _spec != null && (_spec.IsAkimbo || (_pose.UsesLeftHand && !_spec.IsMelee));

        public CharacterWeaponHoldSettings Settings
        {
            get => _settings;
            set
            {
                _settings = value;
                _resolved = null;
                RestoreBones();
                _boundAnimator = null;
                RemoveModel();
                _weaponId = null;
            }
        }

        public ViewmodelCatalog Catalog
        {
            get
            {
                if (!_catalogResolved)
                {
                    _catalog = ViewmodelCatalog.Load();
                    _catalogResolved = true;
                }

                return _catalog;
            }
            set
            {
                _catalog = value;
                _catalogResolved = true;
                RemoveModel();
                _weaponId = null;
            }
        }

        // 空なら同じ GameObject の ICharacterVisualLift、それも無ければ CharacterAnimator が動かした量を使う。
        public ICharacterVisualLift LiftSource
        {
            get => _lift;
            set => _lift = value;
        }

        public static bool Supports(CharacterAnimator character)
        {
            return character != null && (character.GetComponent<PlayerMockBody>() != null || character.GetComponent<EnemyAgent>() != null);
        }

        // 武器を持たせる部品は、設定で明示的に有効にしたときだけ付ける。ゲームが自前の部品を付けた体に重ねると、二重に動くため。
        public static bool AttachIfEnabled(CharacterAnimator character)
        {
            var settings = CharacterWeaponHoldSettings.Load();
            if (settings == null || !settings.AttachToCharacters || !Supports(character) || character.GetComponent<CharacterWeaponHold>() != null)
            {
                return false;
            }

            character.gameObject.AddComponent<CharacterWeaponHold>();
            return true;
        }

        private void Awake()
        {
            // 専用サーバーには画面が無く、見せる相手がいない。
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                enabled = false;
            }
        }

        private void OnDisable()
        {
            RestoreBones();
            Release();
            RestoreCulling();
        }

        private void OnDestroy()
        {
            RemoveModel();
            DestroySafely(_ownedSettings);
        }

        // 同じ骨を LateUpdate で先に回す部品があるので、それより前に戻す。
        private void Update()
        {
            RestoreBones();
        }

        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            RestoreBones();
            FindBody();
            if (!_character.IsBuilt || !BindArms())
            {
                Release();
                return;
            }

            var settings = ResolveSettings();
            var anchor = ReadAnchor(out var weapon);
            SyncModel(weapon);
            SetEnemyModelHidden(_model != null);

            var pose = _character.Parameters;
            if (_contact == null)
            {
                _contact = GetComponent<CharacterHandContact>();
            }

            var held = _model != null && anchor != null && !pose.Dead && !pose.Downed && !_character.IsPlayingEmote
                && (_contact == null || !_contact.TakesRightHand);
            _weight = settings.BlendSeconds > 0f
                ? Mathf.MoveTowards(_weight, held ? 1f : 0f, deltaSeconds / settings.BlendSeconds)
                : held ? 1f : 0f;
            _pitch = Mathf.Lerp(_pitch, held ? AimPitch(anchor, pose) : 0f, 1f - Mathf.Exp(-settings.PitchSharpness * deltaSeconds));
            if (_model != null && _model.gameObject.activeSelf != held)
            {
                _model.gameObject.SetActive(held);
            }

            if (!held)
            {
                ResetSway();
                ResetReloadHand();
                _retract.Reset();
                return;
            }

            MatchBodyVisibility();
            StepSway(settings, pose, deltaSeconds);
            PlaceModel(settings, anchor, pose, deltaSeconds);
            StepReloadHand(settings, deltaSeconds);
            PoseHands(settings);
        }

        private void FindBody()
        {
            if (_character != null)
            {
                return;
            }

            _character = GetComponent<CharacterAnimator>();
            _mock = GetComponent<PlayerMockBody>();
            _enemy = GetComponent<EnemyAgent>();
        }

        private CharacterWeaponHoldSettings ResolveSettings()
        {
            if (_resolved != null)
            {
                return _resolved;
            }

            _resolved = _settings != null ? _settings : CharacterWeaponHoldSettings.Load();
            if (_resolved == null)
            {
                if (_ownedSettings == null)
                {
                    _ownedSettings = ScriptableObject.CreateInstance<CharacterWeaponHoldSettings>();
                    _ownedSettings.hideFlags = HideFlags.DontSave;
                }

                _resolved = _ownedSettings;
            }

            return _resolved;
        }

        private void Release()
        {
            _weight = 0f;
            _pitch = 0f;
            ResetSway();
            ResetReloadHand();
            _retract.Reset();
            if (_model != null)
            {
                _model.gameObject.SetActive(false);
            }

            SetEnemyModelHidden(false);
        }

        // 戻さないと、クリップが書かない指は曲がったまま残り、付け直したときに開いた向きと取り違える。
        private void RestoreBones()
        {
            _left?.Restore();
            _right?.Restore();
            _bent.Restore();
        }

        private Transform ReadAnchor(out WeaponSpec weapon)
        {
            weapon = null;
            _heldWeapon = null;
            if (_enemy != null)
            {
                if (_enemyView == null)
                {
                    _enemyView = GetComponent<EnemyWeaponView>();
                }

                _heldWeapon = _enemy.Weapon;
                weapon = _heldWeapon?.Spec;
                return _enemyView != null && _enemyView.IsShown ? _enemyView.Root : null;
            }

            if (_mock == null || !_mock.IsBuilt)
            {
                return null;
            }

            var controller = _mock.Reader != null ? _mock.Reader.Weapon : null;
            _heldWeapon = controller != null ? controller.Weapon : null;
            weapon = _heldWeapon?.Spec;

            // 体の箱はリグがあると隠れるが、銃の姿勢は毎フレーム決まる。しまっているときは銃だけが消される。
            return _mock.BodyGun.gameObject.activeSelf ? _mock.BodyGun : null;
        }

        private void SyncModel(WeaponSpec spec)
        {
            _spec = spec;
            var settings = ResolveSettings();
            _pose = spec != null ? settings.PoseFor(spec.Id, spec.Category) : settings.DefaultPose;
            var id = spec?.Id;
            if (string.Equals(id, _weaponId, StringComparison.Ordinal))
            {
                return;
            }

            RemoveModel();
            _weaponId = id;
            if (Catalog == null || !Catalog.TryGetWeapon(id, out var entry) || entry.Prefab == null)
            {
                return;
            }

            var instance = VisualPrefab.Instantiate(entry.Prefab, transform, ModelRootName, stripColliders: true);
            VisualPrefab.SetLayer(instance, gameObject.layer);
            _model = instance.transform;
            var sockets = new WeaponSockets(_model);
            _muzzle = sockets.Muzzle != null ? _model.InverseTransformPoint(sockets.Muzzle.position) : settings.Muzzle;
            _sight = sockets.Sight != null ? _model.InverseTransformPoint(sockets.Sight.position) : Vector3.zero;
            _supportSocket = sockets.Support != null ? _model.InverseTransformPoint(sockets.Support.position) : (Vector3?)null;
            _magazineSocket = sockets.Magazine != null ? _model.InverseTransformPoint(sockets.Magazine.position) : (Vector3?)null;
            foreach (var socket in instance.GetComponentsInChildren<WeaponSocket>(true))
            {
                // 目印を残すと、体の子から銃口を探す発砲の演出が、一人称の銃でなくこちらを拾いうる。Destroy は次のフレームまで残るので、すぐ消す。
                DestroyImmediate(socket);
            }

            // 見え方を体に合わせて点け直すので、プレハブで消してある物は混ぜない。
            _modelRenderers = Array.FindAll(instance.GetComponentsInChildren<Renderer>(true), r => r.enabled);
        }

        private void RemoveModel()
        {
            if (_model != null)
            {
                DestroySafely(_model.gameObject);
            }

            _model = null;
            _modelRenderers = Array.Empty<Renderer>();
        }

        private void SetEnemyModelHidden(bool hidden)
        {
            if (_enemyView != null)
            {
                _enemyView.HidesModel = hidden;
            }
        }

        // ViewRig は視点を変えるたびに子孫のレンダラーを書き換えるので、毎フレーム体に合わせる。
        private void MatchBodyVisibility()
        {
            var body = _boundAnimator.GetComponentInChildren<SkinnedMeshRenderer>();
            var mode = body != null ? body.shadowCastingMode : ShadowCastingMode.On;
            foreach (var modelRenderer in _modelRenderers)
            {
                if (modelRenderer != null)
                {
                    modelRenderer.shadowCastingMode = mode;
                    modelRenderer.enabled = body == null || body.enabled;
                }
            }
        }

        // 構えの向きは、リロードや持ち替えで銃だけを倒す分も含むので、プレイヤーは目の向きから取る。
        private float AimPitch(Transform anchor, CharacterPoseParameters pose)
        {
            if (pose.Swimming || pose.Parkour != 0 || pose.WallRun != 0 || (_mock != null && _mock.Reader != null && _mock.Reader.Current.IsProne))
            {
                return 0f;
            }

            if (_enemy != null)
            {
                return _enemy.Weapon == null || _enemy.Weapon.IsReloading ? 0f : Mathf.DeltaAngle(0f, anchor.localEulerAngles.x);
            }

            var rig = _mock.Reader != null ? _mock.Reader.Rig : null;
            var eye = rig != null ? rig.Eye : null;
            return eye != null ? Mathf.DeltaAngle(0f, eye.localEulerAngles.x) : 0f;
        }

        private void BendTorso(CharacterWeaponHoldSettings settings, float degrees)
        {
            foreach (var bone in _torso)
            {
                _bent.Turn(bone, Pitch(degrees * settings.TorsoShare(degrees) / _torso.Count));
            }

            _bent.Turn(_head, Pitch(degrees * settings.HeadPitchShare));
        }

        private Quaternion Pitch(float degrees)
        {
            return Quaternion.AngleAxis(degrees, transform.right);
        }

        private float Lift()
        {
            var source = _lift;
            if (IsUnusable(source))
            {
                source = TryGetComponent<ICharacterVisualLift>(out var found) ? found : null;
            }

            if (!IsUnusable(source))
            {
                return source.Lift;
            }

            var feet = _character.FootRig;
            return _character.VisualHeightOffset - (feet != null ? feet.PelvisDrop : 0f);
        }

        // 破棄された部品はインターフェイスの参照のままでは == null にならない。止めた部品は最後のずれを返し続けうる。
        private static bool IsUnusable(ICharacterVisualLift source)
        {
            return source == null
                || (source is UnityEngine.Object unityObject && unityObject == null)
                || (source is Behaviour behaviour && !behaviour.isActiveAndEnabled);
        }

        // 体の移動・向き・傾きと、段差や足合わせの上下を除いた、アニメーションの胸の姿勢。銃の構えには、それらがもう入っている。
        // liftMeters と rigRiseMeters は、どちらも当たり判定の足元からの上下で、差がリグの中で腰を動かした分になる。
        public static Pose AnimatedChest(Vector3 chest, Quaternion chestRotation, Transform rig, float liftMeters, float rigRiseMeters)
        {
            var toRig = Quaternion.Inverse(rig.rotation);
            return new Pose(
                (toRig * (chest - rig.position)) + (Vector3.up * (rigRiseMeters - liftMeters)), toRig * chestRotation);
        }

        // 体が大きく動く姿勢では、歩きの揺れでなくその動作を拾う。
        public static float SwayTarget(CharacterWeaponHoldSettings settings, CharacterPoseParameters pose, bool prone)
        {
            if (pose.Swimming || pose.Slide || pose.Parkour != 0 || pose.WallRun != 0 || prone)
            {
                return 0f;
            }

            return pose.Aim ? settings.SwayAimShare : 1f;
        }

        private void StepSway(CharacterWeaponHoldSettings settings, CharacterPoseParameters pose, float deltaSeconds)
        {
            var rig = _character.Rig;
            if (_torso.Count == 0 || rig == null)
            {
                ResetSway();
                return;
            }

            var prone = _mock != null && _mock.Reader != null && _mock.Reader.Current.IsProne;
            var target = SwayTarget(settings, pose, prone);
            _swayWeight = settings.BlendSeconds > 0f ? Mathf.MoveTowards(_swayWeight, target, deltaSeconds / settings.BlendSeconds) : target;

            var chest = _torso[_torso.Count - 1];
            var feet = transform.TransformPoint(new Vector3(0f, _character.FeetLocalY(), 0f));
            var animated = AnimatedChest(chest.position, chest.rotation, rig, Lift(), Vector3.Dot(rig.position - feet, transform.up));
            _sway.Step(animated.position, animated.rotation, settings.SwaySharpness, deltaSeconds);
        }

        private void ResetSway()
        {
            _sway.Reset();
            _swayWeight = 0f;
        }

        private void PlaceModel(CharacterWeaponHoldSettings settings, Transform anchor, CharacterPoseParameters pose, float deltaSeconds)
        {
            // 水平に構えた位置を決めてから、胴の傾きと一緒に肩を軸に回す。握りを軸に回すと、手首だけが折れる。
            var shoulder = _right.Upper.position;
            var level = Quaternion.Inverse(Pitch(_pitch)) * anchor.rotation;

            // 肩を軸にした計算はアニメーションの揺れを打ち消すので、揺れは構えに足す。先に足し、頭の高さと腕の届く範囲の補正を揺れた銃にかける。
            var swayOffset = transform.rotation * _sway.Offset(settings.SwayPositionShare * _swayWeight, settings.SwayMaxMeters);
            var swayTurn = transform.rotation * _sway.Turn(settings.SwayRotationShare * _swayWeight, settings.SwayMaxDegrees)
                * Quaternion.Inverse(transform.rotation);
            var swayed = swayTurn * level;

            // 構えは当たり判定の体に付き、段差で体と別に跳ぶ。
            _model.SetPositionAndRotation(anchor.position + (transform.up * Lift()) + (level * settings.GripFromAnchor) + swayOffset, swayed);

            // キットの構えは箱の中心を目の高さに置くので、握りから照準まで高い銃は顔にめり込む。
            var above = Vector3.Dot(_model.TransformPoint(_sight) - _head.position, transform.up) - settings.EyeAboveHeadBone;
            if (above > 0f)
            {
                _model.position -= transform.up * above;
            }

            // キットの構えは握りが顔のすぐ前で、前腕が立って手首が折れる。
            var fromShoulder = _model.position - shoulder;
            _raised = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(settings.LoweredHeight, settings.RaisedHeight, Vector3.Dot(fromShoulder, transform.up)));
            var shortBy = _pose.RaisedForward - Vector3.Dot(fromShoulder, transform.forward);
            if (shortBy > 0f)
            {
                fromShoulder += transform.forward * (shortBy * _raised);
            }

            BendTorso(settings, _pitch * _weight);

            // 腰だめの銃は肩より下にあり、下を向くと肩を軸に回した先が体の中に入るので、胴の傾きの分だけ回す。
            _elbowTilt = Pitch(_pitch * Mathf.Lerp(settings.TorsoShare(_pitch), 1f, _raised));
            _model.SetPositionAndRotation(_right.Upper.position + (_elbowTilt * fromShoulder), Pitch(_pitch) * swayed);
            RetractFromWall(settings, pose, deltaSeconds);

            // しゃがみや遮蔽の姿勢で肩が銃から離れると腕が届かないので、届くところまで銃を寄せる。
            var toWrist = _right.WristFor(RightGrip()) - _right.Upper.position;
            var beyond = toWrist.magnitude - _right.MaxReach;
            if (beyond > 0f)
            {
                _model.position -= toWrist.normalized * beyond;
            }
        }

        private void PoseHands(CharacterWeaponHoldSettings settings)
        {
            PoseArm(_right, RightGrip(), settings.RightElbow);
            if (_pose.UsesLeftHand && !_spec.IsMelee && !_spec.IsAkimbo)
            {
                // 手のひらを上にして支えるので、肘が外へ開いていると前腕が半回転近くねじれる。弾倉や腰へ動かす間は銃の下に入れない。
                var under = _pose.LeftElbowUnder * _raised * _reloadHand.Weights.SupportWeight;
                PoseArm(_left, ReloadGrip(settings, LeftGrip(settings)), Vector3.Lerp(settings.LeftElbow, settings.LeftElbowUnder, under));
            }
        }

        private HandGrip RightGrip()
        {
            return new HandGrip(
                _model.TransformPoint(_pose.Grip), _model.rotation * Quaternion.Euler(_pose.GripTiltDegrees, 0f, 0f) * Vector3.forward, _model.up);
        }

        private HandGrip LeftGrip(CharacterWeaponHoldSettings settings)
        {
            var support = _pose.HasSupport
                ? _pose.Support
                : _supportSocket ?? new Vector3(0f, _muzzle.y - settings.SupportDrop, _muzzle.z * settings.SupportFraction);
            var grip = new HandGrip(
                _model.TransformPoint(support), _model.rotation * _pose.LeftFingers, _model.rotation * _pose.LeftThumb);
            if (!_pose.SlidesSupport)
            {
                return grip;
            }

            var fromShoulder = _left.WristFor(grip) - _left.Upper.position;
            var slide = Mathf.Min(
                HumanArm.SlideIntoReach(fromShoulder, _model.forward, _left.MaxReach), Mathf.Max(0f, support.z - settings.MinSupportForward));
            return new HandGrip(grip.Position - (_model.forward * slide), grip.Fingers, grip.Thumb);
        }

        private void PoseArm(HumanArm arm, HandGrip grip, Vector3 elbow)
        {
            var weight = arm.IsRight || _contact == null ? _weight : LeftArmWeight(_weight, _contact.LeftWeight);
            arm.Reach(grip, arm.Upper.position + (_elbowTilt * transform.rotation * elbow), weight);
        }

        // はしご・縁・握る点に合わせた左手 (CharacterHandContact が先に曲げる) は、その分だけ譲る。
        // 足して 1 を超えると、同じ腕を二つの先へ引き合って手首が間で止まる。
        public static float LeftArmWeight(float holdWeight, float contactLeftWeight)
        {
            return Mathf.Clamp01(holdWeight) * (1f - Mathf.Clamp01(contactLeftWeight));
        }

        private bool BindArms()
        {
            var animator = _character.Animator;
            if (animator != null && animator == _boundAnimator)
            {
                if (_right == null || _left == null || _head == null)
                {
                    return false;
                }

                KeepAnimating(animator);
                return true;
            }

            RestoreCulling();
            ResetSway();
            _boundAnimator = animator;
            _torso = HumanTorso.AboveLegs(animator);
            _head = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            _hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            var arms = ArmSpec(ResolveSettings().Arms);
            _right = HumanArm.Bind(animator, true, arms);
            _left = HumanArm.Bind(animator, false, arms);
            if (_right == null || _left == null || _head == null)
            {
                return false;
            }

            KeepAnimating(animator);
            return true;
        }

        private HumanArmSpec ArmSpec(HumanArmSettings arms)
        {
            try
            {
                return arms != null ? arms.ToSpec() : HumanArmSpec.Default;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の腕の設定が使えないので、既定値で曲げます: {e.Message}", this);
                return HumanArmSpec.Default;
            }
        }

        // 一人称では影だけの体が画面の外で止まり、三人称へ替えた最初のフレームに、足を合わせる前の高さで写る。
        private void KeepAnimating(Animator animator)
        {
            if (_mock == null || _cullingChanged == animator)
            {
                return;
            }

            _originalCulling = animator.cullingMode;
            _cullingChanged = animator;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private void RestoreCulling()
        {
            if (_cullingChanged != null)
            {
                _cullingChanged.cullingMode = _originalCulling;
            }

            _cullingChanged = null;
        }

        private static void DestroySafely(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
