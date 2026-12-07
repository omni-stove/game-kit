using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 角度からずれとコマを決めるのは FacePartsModel が持ち、ここは顔の骨とカメラを読んでパーツの Renderer に書くことだけを受け持つ。
    [DisallowMultipleComponent]
    public sealed class FacePartsRig : MonoBehaviour
    {
        public const string LogTag = "[FaceParts]";

        public const string DefaultsSource = "built-in defaults";

        public const string ShaderName = "GameKit/FacePart";

        // xy: UV のずれ、z: アトラスのコマの番号。ShaderName のシェーダーが読む。
        public const string ParamsProperty = "_FacePartParams";

        private static readonly int _paramsId = Shader.PropertyToID(ParamsProperty);

        [SerializeField, Tooltip("パーツごとの角度とずれ・コマの JSON。空なら Resources/" + FacePartsJson.ResourcePath + " から読み、それも無ければ既定の値で動かす")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("顔の向きを読む Transform (頭の骨など)。空ならこの GameObject")]
        private Transform _face;

        [SerializeField, Tooltip("顔の Transform のローカルで、顔の正面を指す軸")]
        private Vector3 _faceForwardAxis = Vector3.forward;

        [SerializeField, Tooltip("顔の Transform のローカルで、顔の上を指す軸")]
        private Vector3 _faceUpAxis = Vector3.up;

        [SerializeField, Tooltip("角度を測るカメラ。空なら Camera.main")]
        private Camera _camera;

        [SerializeField]
        private List<FacePartBinding> _bindings = new List<FacePartBinding>();

        private FacePartsModel _model;
        private string _source;
        private MaterialPropertyBlock _block;
        private readonly HashSet<string> _warnedIds = new HashSet<string>(StringComparer.Ordinal);
        private bool _warnedNoCamera;
        private bool _warnedMissingTuning;

        public string Source
        {
            get
            {
                Load();
                return _source;
            }
        }

        public FacePartsModel Model
        {
            get
            {
                Load();
                return _model;
            }
        }

        public TextAsset Tuning
        {
            get => _tuning.Asset;
            set
            {
                _tuning = value;
                _model = null;
                _source = null;
            }
        }

        public Transform Face
        {
            get => _face;
            set => _face = value;
        }

        // 骨の軸は書き出したツールで違う (Blender の骨は Y が先へ伸びるなど) ので、モデルごとに合わせる。
        public void SetFaceAxes(Vector3 forward, Vector3 up)
        {
            if (!IsFinite(forward) || forward.sqrMagnitude < 1e-12f || !IsFinite(up) || Vector3.Cross(up, forward).sqrMagnitude < 1e-12f)
            {
                throw new ArgumentException("face axes must be finite, non-zero and not parallel");
            }

            _faceForwardAxis = forward;
            _faceUpAxis = up;
        }

        public Vector3 FaceForwardAxis => _faceForwardAxis;

        public Vector3 FaceUpAxis => _faceUpAxis;

        public Camera TargetCamera
        {
            get => _camera;
            set => _camera = value;
        }

        public IReadOnlyList<FacePartBinding> Bindings => _bindings;

        public void Bind(FacePartBinding binding)
        {
            _bindings.Add(binding ?? throw new ArgumentNullException(nameof(binding)));
        }

        public void ClearBindings()
        {
            _bindings.Clear();
            _warnedIds.Clear();
        }

        // カットで視点が飛んだときに呼ぶ。前のコマに引きずられずに、次の Tick で今の角度のコマを選び直す。
        public void Cut()
        {
            Model.Reset();
        }

        // 骨はアニメーションの後に動き、カメラも LateUpdate で置かれることが多いので、描く直前の LateUpdate で測る。
        private void LateUpdate()
        {
            Tick();
        }

        internal void Tick()
        {
            var camera = _camera != null ? _camera : Camera.main;
            if (camera == null)
            {
                if (!_warnedNoCamera)
                {
                    _warnedNoCamera = true;
                    Debug.LogWarning(FacePartsRigLog.NoCamera(name), this);
                }

                return;
            }

            _warnedNoCamera = false;
            var face = _face != null ? _face : transform;
            var view = FaceViewAngles.Of(
                face.position.ToNumerics(),
                face.TransformDirection(_faceForwardAxis).ToNumerics(),
                face.TransformDirection(_faceUpAxis).ToNumerics(),
                camera.transform.position.ToNumerics());

            var model = Model;
            model.Step(view);
            Apply(model);
        }

        private void Apply(FacePartsModel model)
        {
            _block ??= new MaterialPropertyBlock();
            foreach (var binding in _bindings)
            {
                if (binding == null || binding.Renderer == null)
                {
                    continue;
                }

                if (!model.TryFind(binding.PartId, out var pose))
                {
                    if (_warnedIds.Add(binding.PartId ?? string.Empty))
                    {
                        Debug.LogWarning(FacePartsRigLog.UnknownPart(binding.PartId, _source), this);
                    }

                    continue;
                }

                var value = new Vector4(pose.Offset.X, pose.Offset.Y, pose.Cell, 0f);
                if (binding.MaterialIndex == FacePartBinding.AllMaterials)
                {
                    Write(binding.Renderer, value);
                }
                else
                {
                    Write(binding.Renderer, binding.MaterialIndex, value);
                }
            }
        }

        private void Write(Renderer renderer, Vector4 value)
        {
            renderer.GetPropertyBlock(_block);
            _block.SetVector(_paramsId, value);
            renderer.SetPropertyBlock(_block);
        }

        private void Write(Renderer renderer, int materialIndex, Vector4 value)
        {
            renderer.GetPropertyBlock(_block, materialIndex);
            _block.SetVector(_paramsId, value);
            renderer.SetPropertyBlock(_block, materialIndex);
        }

        private void Load()
        {
            if (_model != null)
            {
                return;
            }

            var spec = ReadSpec(out _source);
            _model = new FacePartsModel(spec);
            _warnedIds.Clear();
            Debug.Log(FacePartsRigLog.Tuning(_source, spec.Parts.Count), this);
        }

        private FacePartsSpec ReadSpec(out string source)
        {
            string text;
            string sourceName;
            if (_tuning.IsSet)
            {
                text = _tuning.Asset.text;
                sourceName = _tuning.Asset.name;
                source = "'" + sourceName + "'";
            }
            else
            {
                var asset = Resources.Load<TextAsset>(FacePartsJson.ResourcePath);
                if (asset == null)
                {
                    source = DefaultsSource;
                    if (!_warnedMissingTuning)
                    {
                        _warnedMissingTuning = true;
                        Debug.LogWarning(FacePartsRigLog.MissingTuning(FacePartsJson.ResourcePath), this);
                    }

                    return FacePartsSpec.Default;
                }

                text = asset.text;
                Resources.UnloadAsset(asset);
                sourceName = "Resources/" + FacePartsJson.ResourcePath + ".json";
                source = "Resources/" + FacePartsJson.ResourcePath;
            }

            try
            {
                return FacePartsJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 誤りで顔を止めず、既定の値で続けて誤りの場所をログに残す。
                Debug.LogError(FacePartsRigLog.TuningRejected(e.Message), this);
                source = DefaultsSource;
                return FacePartsSpec.Default;
            }
        }

        private static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.x) && !float.IsInfinity(value.x)
                && !float.IsNaN(value.y) && !float.IsInfinity(value.y)
                && !float.IsNaN(value.z) && !float.IsInfinity(value.z);
        }
    }

    internal static class FacePartsRigLog
    {
        public const string Tag = FacePartsRig.LogTag;

        public static string Tuning(string source, int partCount)
        {
            return Tag + " tuning=" + source + " parts=" + partCount;
        }

        public static string MissingTuning(string resourcePath)
        {
            return Tag + " no tuning JSON in the field or at Resources/" + resourcePath + "; using the built-in defaults";
        }

        public static string TuningRejected(string message)
        {
            return Tag + " " + message + "; using the built-in defaults";
        }

        public static string UnknownPart(string partId, string source)
        {
            return Tag + " no part '" + partId + "' in " + source + "; its renderer is left as it is";
        }

        public static string NoCamera(string rigName)
        {
            return Tag + " no camera for '" + rigName + "'; set the camera reference or tag a camera MainCamera";
        }
    }
}
