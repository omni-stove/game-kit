using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "FirstPersonArmsSettings", menuName = "Shooter/First Person Arms Settings")]
    public sealed class FirstPersonArmsSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/FirstPersonArmsSettings";

        public const string DefaultRightRendererName = "RightArm";
        public const string DefaultLeftRendererName = "LeftArm";
        public const string DefaultMagazinePartName = "Magazine";
        public const float DefaultPalmDepthMeters = 0.025f;
        public const float DefaultHandSharpness = 30f;
        public const float DefaultGunGripPitchDegrees = 20f;
        public const float DefaultSupportFraction = 0.5f;
        public const float DefaultSupportDropMeters = 0.03f;

        public static readonly Vector3 DefaultShoulder = new Vector3(0.2f, -0.28f, -0.1f);
        public static readonly Vector3 DefaultElbow = new Vector3(0.5f, -0.8f, -0.2f);
        public static readonly Vector3 DefaultAwayOffset = new Vector3(-0.14f, -0.28f, -0.12f);
        public static readonly Vector3 DefaultMuzzle = new Vector3(0f, 0f, 0.3f);
        public static readonly Vector3 DefaultHandgunSupport = new Vector3(-0.02f, -0.02f, 0.02f);
        public static readonly Vector3 DefaultHandgunMagazine = new Vector3(-0.02f, -0.02f, 0.03f);
        public static readonly Vector3 DefaultLongGunMagazine = new Vector3(-0.03f, 0.01f, 0.35f);

        [SerializeField, Tooltip("腕と手のモデル。人型の Animator を根に持ち、右腕と左腕を別の Renderer にしたプレハブ。空なら腕を出さない")]
        private GameObject _armsPrefab;

        [SerializeField, Tooltip("右腕の Renderer を持つ、プレハブの根の直下の子の名前")]
        private string _rightRendererName = DefaultRightRendererName;

        [SerializeField, Tooltip("左腕の Renderer を持つ、プレハブの根の直下の子の名前")]
        private string _leftRendererName = DefaultLeftRendererName;

        [Header("肩と肘")]
        [SerializeField, Tooltip("カメラから見た右肩の位置 (m)。左肩は左右を返す。手が届かなければ肩を握りへ寄せる")]
        private Vector3 _shoulder = DefaultShoulder;

        [SerializeField, Tooltip("カメラから見た、右の肘を曲げる向き。左は左右を返す")]
        private Vector3 _elbow = DefaultElbow;

        [Header("握り")]
        [SerializeField, Min(0f), Tooltip("握る物の中心から手のひらの骨までの、手の甲の側への長さ (m)")]
        private float _palmDepthMeters = DefaultPalmDepthMeters;

        [SerializeField, Range(-90f, 90f), Tooltip("銃把を握る右手の指を、銃の前から下へ傾ける角度 (度)")]
        private float _gunGripPitchDegrees = DefaultGunGripPitchDegrees;

        [SerializeField, Tooltip("銃口のソケットが無い武器モデルで、握りから見た銃口の位置 (m)")]
        private Vector3 _muzzle = DefaultMuzzle;

        [SerializeField, Range(0f, 1f), Tooltip("支えのソケットが無い長物で、左手を置く位置の、握りから銃口までの割合")]
        private float _supportFraction = DefaultSupportFraction;

        [SerializeField, Min(0f), Tooltip("支えのソケットが無い長物で、左手を銃口の高さから下げる長さ (m)")]
        private float _supportDropMeters = DefaultSupportDropMeters;

        [SerializeField, Tooltip("拳銃を支える左手の、握りから見た位置 (m)")]
        private Vector3 _handgunSupport = DefaultHandgunSupport;

        [Header("リロード")]
        [SerializeField, Tooltip("弾倉が分かれている武器モデルの、弾倉の部品 (MeshFilter) の名前。あれば左手と一緒に抜き差しする")]
        private string _magazinePartName = DefaultMagazinePartName;

        [SerializeField, Tooltip("弾倉の部品が無い拳銃で、左手が弾倉を持つ、握りから見た位置 (m)")]
        private Vector3 _handgunMagazine = DefaultHandgunMagazine;

        [SerializeField, Tooltip("弾倉の部品が無い長物で、左手が弾倉を持つ位置。x と y は握りから見た位置 (m)、z は握りから銃口までの割合")]
        private Vector3 _longGunMagazine = DefaultLongGunMagazine;

        [SerializeField, Tooltip("弾を取りに離れきった左手の、弾倉から見た位置 (m)。向きはカメラに合わせる")]
        private Vector3 _awayOffset = DefaultAwayOffset;

        [SerializeField, Min(0.01f), Tooltip("リロード中の左手を狙いへ寄せる速さ (1/秒)。大きいほど速い")]
        private float _handSharpness = DefaultHandSharpness;

        public GameObject ArmsPrefab
        {
            get => _armsPrefab;
            set => _armsPrefab = value;
        }

        public string RightRendererName
        {
            get => _rightRendererName;
            set => _rightRendererName = value;
        }

        public string LeftRendererName
        {
            get => _leftRendererName;
            set => _leftRendererName = value;
        }

        public Vector3 Shoulder
        {
            get => _shoulder;
            set => _shoulder = value;
        }

        public Vector3 Elbow
        {
            get => _elbow;
            set => _elbow = value;
        }

        public float PalmDepthMeters
        {
            get => _palmDepthMeters;
            set => _palmDepthMeters = value;
        }

        public float GunGripPitchDegrees
        {
            get => _gunGripPitchDegrees;
            set => _gunGripPitchDegrees = value;
        }

        public Vector3 Muzzle
        {
            get => _muzzle;
            set => _muzzle = value;
        }

        public float SupportFraction
        {
            get => _supportFraction;
            set => _supportFraction = value;
        }

        public float SupportDropMeters
        {
            get => _supportDropMeters;
            set => _supportDropMeters = value;
        }

        public Vector3 HandgunSupport
        {
            get => _handgunSupport;
            set => _handgunSupport = value;
        }

        public string MagazinePartName
        {
            get => _magazinePartName;
            set => _magazinePartName = value;
        }

        public Vector3 HandgunMagazine
        {
            get => _handgunMagazine;
            set => _handgunMagazine = value;
        }

        public Vector3 LongGunMagazine
        {
            get => _longGunMagazine;
            set => _longGunMagazine = value;
        }

        public Vector3 AwayOffset
        {
            get => _awayOffset;
            set => _awayOffset = value;
        }

        public float HandSharpness
        {
            get => _handSharpness;
            set => _handSharpness = value;
        }

        public static FirstPersonArmsSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.FirstPersonArms);
            return fromContent != null ? fromContent : Resources.Load<FirstPersonArmsSettings>(ResourcePath);
        }
    }
}
