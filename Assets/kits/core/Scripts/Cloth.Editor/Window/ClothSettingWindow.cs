using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothSettingWindow : EditorWindow
    {
        public const string OpenMenuPath = "CONTEXT/ClothSetting/Open Cloth Editor";
        public const string WindowTitle = "Cloth Setting";
        public const string LogTag = ClothPresetLibrary.LogTag;

        public const string MeshProperty = "_mesh";
        public const string PartsProperty = "_parts";
        public const string MotionProperty = "_motion";
        public const string CollisionProperty = "_collision";
        public const string LightweightProperty = "_lightweight";
        public const string ReductionProperty = "_reduction";
        public const string ReductionRatioProperty = "_reductionRatio";
        public const string WeldDistanceProperty = "_weldDistance";
        public const string ThicknessProperty = "_thickness";
        public const string FrictionProperty = "_friction";
        public const string SelfCollisionProperty = "_selfCollision";

        public const float PartListWidth = 180f;
        public const float MaxBrushRadius = 0.5f;
        public const float MinWindowWidth = 520f;
        public const float MinWindowHeight = 360f;

        private static readonly int _controlHint = nameof(ClothSettingWindow).GetHashCode();

        [SerializeField]
        private ClothSetting _setting;

        [SerializeField]
        private int _partIndex;

        [SerializeField]
        private ClothSettingTab _tab = ClothSettingTab.Range;

        [SerializeField]
        private ClothBrushSettings _brush = new ClothBrushSettings();

        [SerializeField]
        private bool _painting = true;

        [SerializeField]
        private GameObject _model;

        [SerializeField]
        private AnimationClip _clip;

        [SerializeField]
        private string _pinPresetId = string.Empty;

        private readonly List<string> _partIds = new List<string>();
        private readonly Dictionary<ClothSettingTab, ToolbarToggle> _tabToggles = new Dictionary<ClothSettingTab, ToolbarToggle>();

        private SerializedObject _serialized;
        private ClothPreviewSession _preview;
        private ClothPaintView _paintView;

        private ObjectField _settingField;
        private PropertyField _meshField;
        private ObjectField _modelField;
        private ObjectField _clipField;
        private Button _playButton;
        private HelpBox _message;
        private VisualElement _body;
        private ListView _partList;
        private TextField _idField;
        private Button _removeButton;
        private VisualElement _tabBody;

        private bool _bakeStale = true;
        private bool _colorsStale = true;
        private bool _hasHover;
        private ClothBrushHit _hover;
        private float[] _strokeWeights;
        private ClothPaintLayer _strokeLayer;
        private int _strokeGroup = -1;
        private string _paintProblem;

        public ClothSetting Setting => _setting;

        public int SelectedPartIndex => HasPart ? _partIndex : -1;

        public ClothSettingTab Tab => _tab;

        public ClothBrushSettings Brush => _brush ??= new ClothBrushSettings();

        public bool IsPreviewing => _preview != null;

        public string LastError { get; private set; } = string.Empty;

        private bool HasPart => _setting != null && _partIndex >= 0 && _partIndex < _setting.Parts.Count;

        private SerializedObject Serialized
        {
            get
            {
                if (_setting == null)
                {
                    return null;
                }

                if (_serialized == null || _serialized.targetObject != _setting)
                {
                    _serialized?.Dispose();
                    _serialized = new SerializedObject(_setting);
                }

                return _serialized;
            }
        }

        public static ClothSettingWindow Open(ClothSetting setting)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            var window = GetWindow<ClothSettingWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = new Vector2(MinWindowWidth, MinWindowHeight);
            window.SetSetting(setting);
            window.Show();
            return window;
        }

        [MenuItem(OpenMenuPath)]
        private static void OpenFromMenu(MenuCommand command)
        {
            Open((ClothSetting)command.context);
        }

        [OnOpenAsset]
        private static bool OpenFromAsset(int instanceId, int line)
        {
            if (!(EditorUtility.InstanceIDToObject(instanceId) is ClothSetting setting))
            {
                return false;
            }

            Open(setting);
            return true;
        }

        public void SetSetting(ClothSetting setting)
        {
            if (setting == _setting)
            {
                RefreshUi();
                return;
            }

            StopPreview();
            EndStroke();
            _setting = setting;
            _partIndex = 0;
            _paintView?.Clear();
            _bakeStale = true;
            _colorsStale = true;
            ClearMessage();
            _settingField?.SetValueWithoutNotify(setting);
            RefreshUi();
        }

        public void SelectTab(ClothSettingTab tab)
        {
            if (!Enum.IsDefined(typeof(ClothSettingTab), tab))
            {
                throw new ArgumentOutOfRangeException(nameof(tab), tab, "is not a cloth setting tab");
            }

            EndStroke();
            _tab = tab;
            _colorsStale = true;
            _hasHover = false;
            RefreshUi();
        }

        public void SelectPart(int index)
        {
            if (_setting == null || index < 0 || index >= _setting.Parts.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "is not a part of the open cloth setting");
            }

            if (index == _partIndex)
            {
                return;
            }

            EndStroke();
            _partIndex = index;
            _colorsStale = true;
            RefreshUi();
        }

        public bool AddPart(string presetId)
        {
            return Try(() => _partIndex = ClothSettingEditing.AddPart(RequireSetting(), presetId));
        }

        public bool RemoveSelectedPart()
        {
            return Try(() => ClothSettingEditing.RemovePart(RequireSetting(), _partIndex));
        }

        public bool RenameSelectedPart(string id)
        {
            return Try(() => ClothSettingEditing.RenamePart(RequireSetting(), _partIndex, id));
        }

        public bool RepaintPinsFromPreset(string presetId)
        {
            return Try(() =>
            {
                ClothSettingEditing.RepaintPins(RequireSetting(), _partIndex, presetId);
                _pinPresetId = presetId;
            });
        }

        public bool Save()
        {
            var saved = Try(() => ClothSettingEditing.Save(RequireSetting()));
            if (saved)
            {
                ShowMessage($"Cooked and saved '{_setting.name}'.", HelpBoxMessageType.Info);
            }

            return saved;
        }

        public bool StartPreview()
        {
            if (_preview != null)
            {
                return true;
            }

            AnimationClip clip = null;
            var started = Try(() =>
            {
                var setting = RequireSetting();
                var renderer = FindRenderer() ?? throw new InvalidOperationException(
                    $"no {nameof(SkinnedMeshRenderer)} in the open scenes draws the mesh of '{setting.name}'; choose the model in Model");
                var animator = ClothPreviewTarget.FindAnimator(_model, renderer);
                clip = _clip != null ? _clip : ClothPreviewTarget.DefaultClip(animator);
                var root = animator != null ? animator.gameObject : _model != null ? _model : renderer.gameObject;
                EndStroke();
                _preview = ClothPreviewSession.Start(setting, renderer, root, clip, EditorApplication.timeSinceStartup);
                EditorApplication.update += TickPreview;
            });
            if (started && clip == null)
            {
                ShowMessage("No animation clip was chosen or found on the model's Animator; the cloth moves only by gravity.", HelpBoxMessageType.Info);
            }

            return started;
        }

        public void StopPreview()
        {
            if (_preview == null)
            {
                return;
            }

            EditorApplication.update -= TickPreview;
            var preview = _preview;
            _preview = null;
            preview.Dispose();
            _bakeStale = true;
            UpdatePlayButton();
            SceneView.RepaintAll();
        }

        private void OnEnable()
        {
            _brush ??= new ClothBrushSettings();
            _paintView = new ClothPaintView();
            Undo.undoRedoPerformed += OnUndoRedo;
            SceneView.duringSceneGui += OnSceneGui;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            StopPreview();
            EndStroke();
            Undo.undoRedoPerformed -= OnUndoRedo;
            SceneView.duringSceneGui -= OnSceneGui;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            _paintView?.Dispose();
            _paintView = null;
            _serialized?.Dispose();
            _serialized = null;
            SceneView.RepaintAll();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            _tabToggles.Clear();

            var header = new Toolbar();
            _settingField = new ObjectField { objectType = typeof(ClothSetting), allowSceneObjects = false, value = _setting };
            _settingField.style.flexGrow = 1f;
            _settingField.RegisterValueChangedCallback(e => SetSetting(e.newValue as ClothSetting));
            header.Add(_settingField);
            header.Add(new ToolbarButton(() => Save()) { text = "Save", tooltip = "Cook the parts again and save the asset" });
            root.Add(header);

            _meshField = new PropertyField { label = "Mesh" };
            _meshField.RegisterValueChangeCallback(_ => OnMeshChanged());
            root.Add(_meshField);

            var preview = new VisualElement();
            preview.style.flexDirection = FlexDirection.Row;
            _modelField = new ObjectField("Model") { objectType = typeof(GameObject), allowSceneObjects = true, value = _model };
            _modelField.style.flexGrow = 1f;
            _modelField.RegisterValueChangedCallback(e => SetModel(e.newValue as GameObject));
            _clipField = new ObjectField("Animation") { objectType = typeof(AnimationClip), allowSceneObjects = false, value = _clip };
            _clipField.style.flexGrow = 1f;
            _clipField.RegisterValueChangedCallback(e =>
            {
                _clip = e.newValue as AnimationClip;
                StopPreview();
            });
            _playButton = new Button(TogglePreview);
            preview.Add(_modelField);
            preview.Add(_clipField);
            preview.Add(_playButton);
            root.Add(preview);

            _message = new HelpBox(string.Empty, HelpBoxMessageType.None);
            _message.style.display = DisplayStyle.None;
            root.Add(_message);

            _body = new TwoPaneSplitView(0, PartListWidth, TwoPaneSplitViewOrientation.Horizontal);
            _body.style.flexGrow = 1f;
            _body.Add(BuildPartPane());
            _body.Add(BuildTabPane());
            root.Add(_body);

            if (!string.IsNullOrEmpty(LastError))
            {
                ShowMessage(LastError, HelpBoxMessageType.Error);
            }

            RefreshUi();
        }

        private VisualElement BuildPartPane()
        {
            var pane = new VisualElement();
            pane.style.minWidth = PartListWidth * 0.5f;

            _partList = new ListView
            {
                itemsSource = _partIds,
                makeItem = () => new Label(),
                bindItem = (element, index) => ((Label)element).text = index < _partIds.Count ? _partIds[index] : string.Empty,
                selectionType = SelectionType.Single,
            };
            _partList.style.flexGrow = 1f;
            _partList.selectedIndicesChanged += indices =>
            {
                foreach (var index in indices)
                {
                    if (index >= 0 && index < _partIds.Count)
                    {
                        SelectPart(index);
                    }

                    return;
                }
            };
            pane.Add(_partList);

            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            var add = new Button { text = "Add", tooltip = "Add a part from a cloth preset" };
            add.clicked += () => ShowPresetMenu(add);
            _removeButton = new Button(() => RemoveSelectedPart()) { text = "Remove" };
            buttons.Add(add);
            buttons.Add(_removeButton);
            pane.Add(buttons);

            _idField = new TextField("Id") { isDelayed = true };
            _idField.RegisterValueChangedCallback(e => RenameSelectedPart(e.newValue));
            pane.Add(_idField);
            return pane;
        }

        private VisualElement BuildTabPane()
        {
            var pane = new VisualElement();
            var tabs = new Toolbar();
            foreach (ClothSettingTab tab in Enum.GetValues(typeof(ClothSettingTab)))
            {
                var captured = tab;
                var toggle = new ToolbarToggle { text = tab.ToString(), value = tab == _tab };
                toggle.RegisterValueChangedCallback(e =>
                {
                    if (e.newValue)
                    {
                        SelectTab(captured);
                    }
                    else if (captured == _tab)
                    {
                        toggle.SetValueWithoutNotify(true);
                    }
                });
                _tabToggles[tab] = toggle;
                tabs.Add(toggle);
            }

            pane.Add(tabs);
            var scroll = new ScrollView();
            scroll.style.flexGrow = 1f;
            _tabBody = new VisualElement();
            scroll.Add(_tabBody);
            pane.Add(scroll);
            return pane;
        }

        private void RefreshUi()
        {
            ClampPart();
            _colorsStale = true;
            SceneView.RepaintAll();
            if (_body == null)
            {
                return;
            }

            _settingField.SetValueWithoutNotify(_setting);
            _modelField.SetValueWithoutNotify(_model);
            _clipField.SetValueWithoutNotify(_clip);
            UpdatePlayButton();
            foreach (var pair in _tabToggles)
            {
                pair.Value.SetValueWithoutNotify(pair.Key == _tab);
            }

            _partIds.Clear();
            var serialized = Serialized;
            if (serialized == null)
            {
                _meshField.Unbind();
                _meshField.style.display = DisplayStyle.None;
                _body.SetEnabled(false);
                _partList.RefreshItems();
                _idField.SetValueWithoutNotify(string.Empty);
                _tabBody.Unbind();
                _tabBody.Clear();
                _tabBody.Add(new HelpBox("Choose a ClothSetting above, or double-click one in the Project window.", HelpBoxMessageType.Info));
                return;
            }

            serialized.Update();
            _meshField.style.display = DisplayStyle.Flex;
            _meshField.bindingPath = MeshProperty;
            _meshField.Bind(serialized);
            _body.SetEnabled(true);

            _partIds.AddRange(ClothSettingEditing.IdsOf(_setting));
            _partList.RefreshItems();
            if (HasPart)
            {
                _partList.SetSelectionWithoutNotify(new[] { _partIndex });
            }
            else
            {
                _partList.ClearSelection();
            }

            _idField.SetEnabled(HasPart);
            _idField.SetValueWithoutNotify(HasPart ? _partIds[_partIndex] : string.Empty);
            _removeButton.SetEnabled(HasPart);
            RebuildTab();
        }

        private void RebuildTab()
        {
            _tabBody.Unbind();
            _tabBody.Clear();
            if (!HasPart)
            {
                _tabBody.Add(new HelpBox("Add a part from a cloth preset with Add.", HelpBoxMessageType.Info));
                return;
            }

            try
            {
                switch (_tab)
                {
                    case ClothSettingTab.Range:
                        BuildBrushTab(ClothPaintLayer.Range);
                        break;
                    case ClothSettingTab.Pin:
                        BuildBrushTab(ClothPaintLayer.Pin);
                        break;
                    case ClothSettingTab.Motion:
                        BuildMotionTab();
                        break;
                    case ClothSettingTab.Collision:
                        BuildCollisionTab();
                        break;
                }
            }
            catch (InvalidOperationException e)
            {
                _tabBody.Add(new HelpBox(e.Message, HelpBoxMessageType.Error));
            }
        }

        private void BuildBrushTab(ClothPaintLayer layer)
        {
            if (_setting.Mesh == null)
            {
                _tabBody.Add(new HelpBox("Set the Mesh to paint on.", HelpBoxMessageType.Warning));
            }
            else if (FindRenderer() == null)
            {
                _tabBody.Add(new HelpBox(
                    "Put a model that draws this mesh in the open scene, or choose it in Model, to paint in the SceneView.",
                    HelpBoxMessageType.Warning));
            }

            var paint = new Toggle("Paint in SceneView") { value = _painting };
            paint.RegisterValueChangedCallback(e =>
            {
                _painting = e.newValue;
                _hasHover = false;
                EndStroke();
                SceneView.RepaintAll();
            });
            _tabBody.Add(paint);

            var brush = Brush;
            var radius = new Slider("Radius", ClothBrushSettings.MinRadius, MaxBrushRadius) { value = brush.Radius, showInputField = true };
            radius.RegisterValueChangedCallback(e =>
            {
                brush.Radius = Mathf.Clamp(e.newValue, ClothBrushSettings.MinRadius, MaxBrushRadius);
                SceneView.RepaintAll();
            });
            _tabBody.Add(radius);

            var strength = new Slider("Strength", 0f, 1f) { value = brush.Strength, showInputField = true };
            strength.RegisterValueChangedCallback(e => brush.Strength = Mathf.Clamp01(e.newValue));
            _tabBody.Add(strength);

            var labels = layer == ClothPaintLayer.Pin
                ? new List<string> { "Fix (blue)", "Free (red)" }
                : new List<string> { "Add", "Erase" };
            var mode = new RadioButtonGroup("Mode", labels) { value = (int)brush.Mode };
            mode.RegisterValueChangedCallback(e =>
            {
                if (Enum.IsDefined(typeof(ClothBrushMode), e.newValue))
                {
                    brush.Mode = (ClothBrushMode)e.newValue;
                    SceneView.RepaintAll();
                }
            });
            _tabBody.Add(mode);
            _tabBody.Add(new Label("Hold Shift to paint the other way. Ctrl+Z takes a stroke back."));

            if (layer != ClothPaintLayer.Pin)
            {
                return;
            }

            var ids = new List<string>(ClothPresetLibrary.Ids());
            if (ids.Count == 0)
            {
                return;
            }

            var chosen = ids.Contains(_pinPresetId) ? _pinPresetId
                : ids.Contains(_partIds[_partIndex]) ? _partIds[_partIndex]
                : ids[0];
            var presets = new PopupField<string>("Preset", ids, chosen);
            presets.RegisterValueChangedCallback(e => _pinPresetId = e.newValue);
            _tabBody.Add(presets);
            _tabBody.Add(new Button(() => RepaintPinsFromPreset(presets.value))
            {
                text = "Repaint Pins From Preset",
                tooltip = "Paint the pins again with the preset's rule, replacing what was painted",
            });
        }

        private void BuildMotionTab()
        {
            var part = PartProperty();
            AddChildFields(RequireRelative(part, MotionProperty));
            _tabBody.Add(new PropertyField(RequireRelative(part, LightweightProperty)));
            var reduction = new PropertyField(RequireRelative(part, ReductionProperty));
            _tabBody.Add(reduction);
            _tabBody.Add(new PropertyField(RequireRelative(part, ReductionRatioProperty)));
            _tabBody.Add(new PropertyField(RequireRelative(part, WeldDistanceProperty)));

            var remesh = new HelpBox($"{ClothReductionKind.Remesh} has no reducer yet, so saving will fail to cook this part.", HelpBoxMessageType.Warning);
            remesh.style.display = _setting.Parts[_partIndex].Reduction == ClothReductionKind.Remesh ? DisplayStyle.Flex : DisplayStyle.None;
            reduction.RegisterValueChangeCallback(e => remesh.style.display =
                (ClothReductionKind)e.changedProperty.enumValueFlag == ClothReductionKind.Remesh ? DisplayStyle.Flex : DisplayStyle.None);
            _tabBody.Add(remesh);
            _tabBody.Bind(Serialized);
        }

        private void BuildCollisionTab()
        {
            var part = _setting.Parts[_partIndex];
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.Add(new Label("Colliders") { style = { flexGrow = 1f, unityFontStyleAndWeight = FontStyle.Bold } });
            header.Add(new Button(RebuildTab) { text = "Find Colliders", tooltip = "Look for ClothColliders in the open scenes again" });
            _tabBody.Add(header);

            var choices = ClothColliderChoices.Build(ClothColliderChoices.SceneIds(), part.Collision.ColliderIds);
            if (choices.Count == 0)
            {
                _tabBody.Add(new HelpBox("No ClothCollider with an Id is in the open scenes.", HelpBoxMessageType.Info));
            }

            foreach (var choice in choices)
            {
                var id = choice.Id;
                var toggle = new Toggle(choice.InScene ? id : id + " (not in the open scenes)") { value = choice.Used };
                toggle.RegisterValueChangedCallback(e =>
                {
                    if (Try(() => ClothSettingEditing.SetColliderUse(RequireSetting(), _partIndex, id, e.newValue)) && _preview != null)
                    {
                        _preview.Deformer.RefreshColliders();
                    }
                });
                _tabBody.Add(toggle);
            }

            var collision = RequireRelative(PartProperty(), CollisionProperty);
            _tabBody.Add(new PropertyField(RequireRelative(collision, ThicknessProperty)));
            _tabBody.Add(new PropertyField(RequireRelative(collision, FrictionProperty)));
            _tabBody.Add(new PropertyField(RequireRelative(collision, SelfCollisionProperty)));
            _tabBody.Bind(Serialized);
        }

        private void AddChildFields(SerializedProperty parent)
        {
            var iterator = parent.Copy();
            var end = parent.GetEndProperty();
            if (!iterator.NextVisible(true))
            {
                return;
            }

            while (!SerializedProperty.EqualContents(iterator, end))
            {
                _tabBody.Add(new PropertyField(iterator.Copy()));
                if (!iterator.NextVisible(false))
                {
                    break;
                }
            }
        }

        private SerializedProperty PartProperty()
        {
            var serialized = Serialized;
            serialized.Update();
            var parts = serialized.FindProperty(PartsProperty)
                ?? throw new InvalidOperationException($"{nameof(ClothSetting)} has no serialized field '{PartsProperty}'");
            if (_partIndex >= parts.arraySize)
            {
                throw new InvalidOperationException($"cloth setting '{_setting.name}' has {parts.arraySize} serialized parts");
            }

            return parts.GetArrayElementAtIndex(_partIndex);
        }

        private static SerializedProperty RequireRelative(SerializedProperty parent, string name)
        {
            return parent.FindPropertyRelative(name)
                ?? throw new InvalidOperationException($"'{parent.propertyPath}' has no serialized field '{name}'");
        }

        private void ShowPresetMenu(VisualElement anchor)
        {
            var menu = new GenericMenu();
            foreach (var id in ClothPresetLibrary.Ids())
            {
                var captured = id;
                menu.AddItem(new GUIContent(captured), false, () => AddPart(captured));
            }

            menu.DropDown(anchor.worldBound);
        }

        private void SetModel(GameObject model)
        {
            if (model != null && EditorUtility.IsPersistent(model))
            {
                _modelField.SetValueWithoutNotify(_model);
                ShowMessage("Choose a model in the open scene, not an asset.", HelpBoxMessageType.Warning);
                return;
            }

            StopPreview();
            EndStroke();
            _model = model;
            _paintView?.Clear();
            _bakeStale = true;
            RefreshUi();
        }

        private void OnMeshChanged()
        {
            EndStroke();
            _paintView?.Clear();
            _bakeStale = true;
            _colorsStale = true;
            SceneView.RepaintAll();
        }

        private void TogglePreview()
        {
            if (_preview != null)
            {
                StopPreview();
            }
            else
            {
                StartPreview();
            }
        }

        private void TickPreview()
        {
            if (_preview == null)
            {
                return;
            }

            try
            {
                if (!_preview.Tick(EditorApplication.timeSinceStartup))
                {
                    StopPreview();
                    ShowMessage("The cloth preview stopped; the Console says why.", HelpBoxMessageType.Warning);
                }
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                StopPreview();
                ShowMessage(e.Message, HelpBoxMessageType.Error);
            }

            SceneView.RepaintAll();
        }

        private void UpdatePlayButton()
        {
            if (_playButton == null)
            {
                return;
            }

            _playButton.text = _preview != null ? "Stop" : "Play";
            _playButton.tooltip = _preview != null
                ? "Stop the preview and put the model back in its pose"
                : "Play the model's animation and move the cloth with the CPU solver";
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                StopPreview();
            }
        }

        private void OnUndoRedo()
        {
            EndStroke();
            _serialized?.Update();
            RefreshUi();
            Repaint();
        }

        private void OnSceneGui(SceneView view)
        {
            if (!CanPaint(out var layer))
            {
                EndStroke();
                return;
            }

            var renderer = FindRenderer();
            if (renderer == null)
            {
                return;
            }

            var current = Event.current;
            var id = GUIUtility.GetControlID(_controlHint, FocusType.Passive);
            var type = current.GetTypeForControl(id);
            try
            {
                if (_bakeStale || type == EventType.MouseDown || (type == EventType.MouseMove && _strokeWeights == null))
                {
                    _paintView.Bake(renderer);
                    _bakeStale = false;
                }

                if (_colorsStale)
                {
                    _paintView.SetColors(ClothPaintColors.For(layer, ClothSettingEditing.GetWeights(_setting, _partIndex, layer)));
                    _colorsStale = false;
                }
            }
            catch (InvalidOperationException e)
            {
                ShowPaintProblem(e.Message);
                return;
            }

            ClearPaintProblem();
            switch (type)
            {
                case EventType.Layout:
                    if (_painting)
                    {
                        HandleUtility.AddDefaultControl(id);
                    }

                    break;
                case EventType.MouseMove:
                    _hasHover = _painting && _paintView.Raycast(HandleUtility.GUIPointToWorldRay(current.mousePosition), out _hover);
                    view.Repaint();
                    break;
                case EventType.MouseLeaveWindow:
                    _hasHover = false;
                    view.Repaint();
                    break;
                case EventType.MouseDown:
                    if (!_painting || current.button != 0 || current.alt)
                    {
                        break;
                    }

                    if (!_paintView.Raycast(HandleUtility.GUIPointToWorldRay(current.mousePosition), out var down))
                    {
                        break;
                    }

                    if (!BeginStroke(layer))
                    {
                        break;
                    }

                    GUIUtility.hotControl = id;
                    _hover = down;
                    _hasHover = true;
                    PaintAt(down, current.shift);
                    current.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id)
                    {
                        break;
                    }

                    if (_paintView.Raycast(HandleUtility.GUIPointToWorldRay(current.mousePosition), out var drag))
                    {
                        _hover = drag;
                        _hasHover = true;
                        PaintAt(drag, current.shift);
                    }

                    current.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id)
                    {
                        break;
                    }

                    GUIUtility.hotControl = 0;
                    EndStroke();
                    current.Use();
                    break;
                case EventType.Repaint:
                    _paintView.Draw();
                    if (_painting && _hasHover)
                    {
                        var mode = current.shift ? ClothBrush.Invert(Brush.Mode) : Brush.Mode;
                        var color = ClothPaintColors.For(layer, ClothBrush.TargetWeight(layer, mode));
                        color.a = 1f;
                        Handles.color = color;
                        Handles.DrawWireDisc(_hover.Point, _hover.Normal, Brush.Radius);
                    }

                    break;
            }
        }

        private bool CanPaint(out ClothPaintLayer layer)
        {
            layer = _tab == ClothSettingTab.Pin ? ClothPaintLayer.Pin : ClothPaintLayer.Range;
            return _paintView != null
                && _preview == null
                && HasPart
                && _setting.Mesh != null
                && (_tab == ClothSettingTab.Range || _tab == ClothSettingTab.Pin);
        }

        // 一筆を 1 つの Undo にまとめ、Ctrl+Z でなぞった分だけを戻せるようにする。
        private bool BeginStroke(ClothPaintLayer layer)
        {
            EndStroke();
            float[] weights;
            try
            {
                weights = ClothSettingEditing.GetWeights(_setting, _partIndex, layer);
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                ShowMessage(e.Message, HelpBoxMessageType.Error);
                return false;
            }

            Undo.IncrementCurrentGroup();
            _strokeGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(layer == ClothPaintLayer.Pin ? ClothSettingEditing.PaintPinsUndo : ClothSettingEditing.PaintRangeUndo);
            _strokeLayer = layer;
            _strokeWeights = weights;
            return true;
        }

        private void PaintAt(ClothBrushHit hit, bool invert)
        {
            if (_strokeWeights == null)
            {
                return;
            }

            try
            {
                var mode = invert ? ClothBrush.Invert(Brush.Mode) : Brush.Mode;
                var target = ClothBrush.TargetWeight(_strokeLayer, mode);
                if (ClothBrush.Paint(_paintView.WorldPositions, _strokeWeights, hit.Point, Brush, target) == 0)
                {
                    return;
                }

                ClothSettingEditing.SetWeights(_setting, _partIndex, _strokeLayer, _strokeWeights);
                _paintView.SetColors(ClothPaintColors.For(_strokeLayer, _strokeWeights));
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                EndStroke();
                ShowMessage(e.Message, HelpBoxMessageType.Error);
            }
        }

        private void EndStroke()
        {
            _strokeWeights = null;
            if (_strokeGroup >= 0)
            {
                Undo.CollapseUndoOperations(_strokeGroup);
                _strokeGroup = -1;
            }
        }

        private SkinnedMeshRenderer FindRenderer()
        {
            return _setting != null ? ClothPreviewTarget.FindRenderer(_model, _setting.Mesh) : null;
        }

        private ClothSetting RequireSetting()
        {
            return _setting != null ? _setting : throw new InvalidOperationException("no cloth setting is open in the window");
        }

        private void ClampPart()
        {
            var count = _setting != null ? _setting.Parts.Count : 0;
            _partIndex = count == 0 ? 0 : Mathf.Clamp(_partIndex, 0, count - 1);
        }

        // 失敗をウィンドウに出して続けられるよう、編集の失敗はここで受け止める。
        private bool Try(Action action)
        {
            try
            {
                action();
                ClearMessage();
                return true;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is NotSupportedException)
            {
                ShowMessage(e.Message, HelpBoxMessageType.Error);
                Debug.LogWarning($"{LogTag} {e.Message}", _setting);
                return false;
            }
            finally
            {
                RefreshUi();
            }
        }

        private void ShowPaintProblem(string message)
        {
            if (_paintProblem == message)
            {
                return;
            }

            _paintProblem = message;
            ShowMessage(message, HelpBoxMessageType.Warning);
        }

        private void ClearPaintProblem()
        {
            if (_paintProblem == null)
            {
                return;
            }

            if (LastError == _paintProblem)
            {
                ClearMessage();
            }

            _paintProblem = null;
        }

        private void ShowMessage(string text, HelpBoxMessageType type)
        {
            LastError = type == HelpBoxMessageType.Error || type == HelpBoxMessageType.Warning ? text : string.Empty;
            if (_message == null)
            {
                return;
            }

            _message.text = text;
            _message.messageType = type;
            _message.style.display = DisplayStyle.Flex;
        }

        private void ClearMessage()
        {
            LastError = string.Empty;
            if (_message == null)
            {
                return;
            }

            _message.text = string.Empty;
            _message.style.display = DisplayStyle.None;
        }
    }
}
