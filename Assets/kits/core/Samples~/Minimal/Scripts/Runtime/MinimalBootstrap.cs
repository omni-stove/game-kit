using System;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    public sealed class MinimalBootstrap : MonoBehaviour
    {
        public const string LogTag = MinimalTexts.LogTag;

        // シューターのセーブ (saves) と別のフォルダーにし、同じプロジェクトでも互いのファイルに触れないようにする。
        public const string SaveFolderName = "GameKitMinimal";

        // 止まった後の 1 フレームで壁を抜けないよう、1 回に進める時間を抑える。
        public const float MaxStepSeconds = 0.1f;

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private MinimalLook _look = new MinimalLook();

        [SerializeField]
        private MinimalStage _stage;

        [SerializeField]
        private Camera _camera;

        private MinimalRecordStore _records;

        public event Action<MinimalTarget> TargetBroken;

        public event Action PlayerFell;

        public MinimalSpec Spec { get; private set; }

        public MinimalGame Game { get; private set; }

        public MinimalTexts Texts { get; private set; }

        public MinimalControls Controls { get; private set; }

        public MinimalRecord Record { get; private set; } = MinimalRecord.Empty;

        public MinimalStage Stage => _stage;

        public Camera Camera => _camera;

        public bool IsReady => Game != null && Controls != null && Texts != null;

        public void Wire(MinimalStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        public void NewGame()
        {
            if (Game != null)
            {
                Game.Ended -= OnEnded;
                Game.TargetBroken -= OnTargetBroken;
                Game.PlayerFell -= OnPlayerFell;
            }

            Game = new MinimalGame(Spec);
            Game.Ended += OnEnded;
            Game.TargetBroken += OnTargetBroken;
            Game.PlayerFell += OnPlayerFell;
            _stage.Place(Spec);
            Game.Start();
        }

        public static MinimalSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                Debug.LogError($"{LogTag} no tuning at Resources/{MinimalResources.TuningPath}.json; using the built-in defaults");
                return MinimalSpec.Default;
            }

            try
            {
                return MinimalSpecJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 調整値の誤りで遊べなくならないよう、既定値で続けて誤りの場所をログに残す。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return MinimalSpec.Default;
            }
        }

        private void Awake()
        {
            var tuning = _tuning.Resolve(() => Resources.Load<TextAsset>(MinimalResources.TuningPath));
            Spec = ReadSpec(tuning != null ? tuning.text : null, tuning != null ? tuning.name : MinimalResources.TuningPath);
            Texts = new MinimalTexts();

            var input = _inputActions.Resolve(() => Resources.Load<TextAsset>(MinimalResources.InputActionsPath));
            if (input == null)
            {
                Debug.LogError($"{LogTag} no input actions at Resources/{MinimalResources.InputActionsPath}.json; the sample cannot be played");
                enabled = false;
                return;
            }

            try
            {
                Controls = MinimalControls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"{LogTag} the input actions '{input.name}' could not be used: {e.Message}");
                enabled = false;
                return;
            }

            _records = new MinimalRecordStore(
                new FileSaveStorage(Path.Combine(Application.persistentDataPath, SaveFolderName)),
                MinimalRecordStore.DefaultSlot,
                message => Debug.LogWarning($"{LogTag} {message}"));
            Record = _records.Load();

            EnsureStage();
            EnsureCamera();
            NewGame();
        }

        private void OnEnable()
        {
            Controls?.Enable();
        }

        private void OnDisable()
        {
            Controls?.Disable();
        }

        private void OnDestroy()
        {
            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady || Controls.IsRebinding)
            {
                return;
            }

            if (Controls.Language.WasPressedThisFrame())
            {
                var language = Texts.SelectNext();
                Debug.Log($"{LogTag} language is now {GameLanguages.Code(language)}; saved to '{Texts.Store.Key}'");
            }

            if (Controls.Rebind.WasPressedThisFrame())
            {
                Controls.StartRebind();
                return;
            }

            if (Controls.ResetBindings.WasPressedThisFrame())
            {
                Controls.ResetBindings();
                Debug.Log($"{LogTag} bindings are back to the defaults");
            }

            if (Game.State == GameModeState.Ended && Controls.Restart.WasPressedThisFrame())
            {
                NewGame();
                return;
            }

            Game.Step(Controls.Read(), Mathf.Min(Time.deltaTime, MaxStepSeconds));
            _stage.PlacePlayer(Game.PlayerPosition, Game.Facing);
        }

        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            var player = MinimalStage.ToUnity(Game.PlayerPosition);
            var focus = player + (Vector3.up * (Spec.PlayerHeight * 0.5f));
            _camera.transform.position = player + MinimalStage.ToUnity(Spec.CameraOffset);
            _camera.transform.LookAt(focus, Vector3.up);
        }

        private void EnsureStage()
        {
            if (_stage != null && _stage.Fits(Spec))
            {
                return;
            }

            // 調整値の的の数がシーンを組んだときと違えば、組み直さなくても遊べるよう Play の間だけ作り直す。
            if (_stage != null)
            {
                Debug.LogWarning($"{LogTag} the stage in the scene does not match the tuning; rebuilding it for this play (rerun the scene builder to keep it)");
                Destroy(_stage.gameObject);
            }

            _stage = MinimalStage.Create(Spec, _look);
        }

        private void EnsureCamera()
        {
            if (_camera != null)
            {
                return;
            }

            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
            }
        }

        private void OnTargetBroken(MinimalTarget target)
        {
            _stage.ShowTarget(target.Index, false);
            TargetBroken?.Invoke(target);
        }

        private void OnPlayerFell()
        {
            PlayerFell?.Invoke();
        }

        private void OnEnded(MinimalOutcome outcome)
        {
            Record = Record.WithPlay(outcome, Game.ElapsedSeconds, Game.TrophyCount);
            try
            {
                _records.Save(Record);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 保存できなくても遊びは続けられるので、止めずにログに残す。
                Debug.LogError($"{LogTag} the record could not be saved to slot '{_records.Slot}': {e.Message}");
            }

            Debug.Log($"{LogTag} {outcome} in {Game.ElapsedSeconds:0.00}s; plays {Record.Plays}, wins {Record.Wins}");
        }
    }
}
