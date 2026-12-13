using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // コマの番号を決めるのは FlipbookClock が持ち、ここは経過秒を数えて SpriteRenderer の絵を替えることだけを受け持つ。
    [DisallowMultipleComponent]
    public sealed class SpriteFlipbook : MonoBehaviour
    {
        public const string LogTag = "[Flipbook]";

        public const string ClipWhat = "clip";

        [SerializeField, Tooltip("クリップごとの速さと繰り返し方の JSON。空なら、絵を入れたクリップを既定の速さで繰り返す")]
        private AssetOverride<TextAsset> _clips;

        [SerializeField, Tooltip("絵を替える SpriteRenderer。空ならこの GameObject のもの")]
        private SpriteRenderer _renderer;

        [SerializeField]
        private List<FlipbookFrames> _frames = new List<FlipbookFrames>();

        [SerializeField, Tooltip("始めに流すクリップの Id。空なら Play が呼ばれるまで絵を替えない")]
        private string _startClipId;

        private readonly Dictionary<string, FlipbookSpec> _defaultClips = new Dictionary<string, FlipbookSpec>(StringComparer.Ordinal);
        private readonly HashSet<string> _warnedIds = new HashSet<string>(StringComparer.Ordinal);
        private IReadOnlyList<FlipbookSpec> _specs;
        private FlipbookSpec _clip;

        // 長く流しても足し込みで桁が落ちないよう double で持ち、1 巡りごとに余りへ戻す。
        private double _seconds;
        private int _frame = -1;

        public TextAsset Clips
        {
            get => _clips.Asset;
            set
            {
                _clips = value;
                _specs = null;
                _warnedIds.Clear();
                if (_clip != null)
                {
                    var id = _clip.Id;
                    _clip = Find(id);
                    _frame = -1;
                }
            }
        }

        public IReadOnlyList<FlipbookSpec> Specs
        {
            get
            {
                Load();
                return _specs;
            }
        }

        public SpriteRenderer Renderer
        {
            get => _renderer != null ? _renderer : GetComponent<SpriteRenderer>();
            set => _renderer = value;
        }

        public IReadOnlyList<FlipbookFrames> Frames => _frames;

        public string StartClipId
        {
            get => SpecGuard.ReferenceId(_startClipId);
            set => _startClipId = value;
        }

        // 流しているクリップの Id。まだ何も流していなければ空。
        public string ClipId => _clip != null ? _clip.Id : string.Empty;

        public FlipbookSpec Clip => _clip;

        // 最後に出したコマの番号。まだ出していなければ -1。
        public int Frame => _frame;

        public float Seconds => (float)_seconds;

        public bool IsDone
        {
            get
            {
                var count = SpritesFor(_clip).Count;
                return count > 0 && FlipbookClock.IsDone(_clip, count, (float)_seconds);
            }
        }

        // 同じ Id ならそのまま流し続ける。状態から毎フレーム呼んでも頭に戻らないようにするため。
        public bool Play(string clipId)
        {
            var id = SpecGuard.ReferenceId(clipId);
            if (_clip != null && string.Equals(_clip.Id, id, StringComparison.Ordinal))
            {
                return true;
            }

            var found = id.Length == 0 ? null : Find(id);
            if (found == null)
            {
                if (_warnedIds.Add(id))
                {
                    Debug.LogWarning(ContentLog.UnknownId(LogTag, ClipWhat, id), this);
                }

                return false;
            }

            _clip = found;
            _seconds = 0d;
            _frame = -1;
            Apply();
            return true;
        }

        public void Restart()
        {
            _seconds = 0d;
            _frame = -1;
            Apply();
        }

        public void SetFrames(string clipId, IReadOnlyList<Sprite> sprites)
        {
            var frames = new FlipbookFrames(clipId, sprites);
            var index = IndexOf(frames.ClipId);
            if (index >= 0)
            {
                _frames[index] = frames;
            }
            else
            {
                _frames.Add(frames);
            }

            _warnedIds.Remove(frames.ClipId);
            if (_clip != null && string.Equals(_clip.Id, frames.ClipId, StringComparison.Ordinal))
            {
                _frame = -1;
                Apply();
            }
        }

        public void Advance(float deltaSeconds)
        {
            if (!SpecGuard.IsNonNegativeFinite(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, nameof(deltaSeconds) + " must be finite and not negative");
            }

            var sprites = SpritesFor(_clip);
            if (sprites.Count == 0 || Renderer == null)
            {
                return;
            }

            _seconds += deltaSeconds;
            var cycle = FlipbookClock.CycleSeconds(_clip, sprites.Count);
            if (_seconds >= cycle)
            {
                _seconds %= cycle;
            }
            else if (_clip.Wrap == FlipbookWrap.Once)
            {
                _seconds = Math.Min(_seconds, sprites.Count / (double)_clip.FramesPerSecond);
            }

            Apply();
        }

        private void Start()
        {
            if (_clip == null && StartClipId.Length > 0)
            {
                Play(StartClipId);
            }
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        private void Apply()
        {
            var sprites = SpritesFor(_clip);
            var renderer = Renderer;
            if (sprites.Count == 0 || renderer == null)
            {
                return;
            }

            var frame = FlipbookClock.FrameAt(_clip, sprites.Count, (float)_seconds);
            var sprite = sprites[frame];

            // 列の空いた欄で絵を消すと、絵の差し忘れが点滅に見えて気付きにくいので、前のコマを残す。
            if (sprite != null)
            {
                renderer.sprite = sprite;
            }

            _frame = frame;
        }

        private FlipbookSpec Find(string id)
        {
            var spec = SpecLists.FindById(Specs, c => c.Id, id);
            if (spec != null)
            {
                return spec;
            }

            if (IndexOf(id) < 0)
            {
                return null;
            }

            if (!_defaultClips.TryGetValue(id, out spec))
            {
                spec = new FlipbookSpec(id);
                _defaultClips.Add(id, spec);
            }

            return spec;
        }

        private IReadOnlyList<Sprite> SpritesFor(FlipbookSpec clip)
        {
            if (clip == null)
            {
                return Array.Empty<Sprite>();
            }

            var index = IndexOf(clip.Id);
            return index >= 0 ? _frames[index].Sprites : Array.Empty<Sprite>();
        }

        private int IndexOf(string clipId)
        {
            for (var i = 0; i < _frames.Count; i++)
            {
                if (_frames[i] != null && string.Equals(_frames[i].ClipId, clipId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private void Load()
        {
            if (_specs != null)
            {
                return;
            }

            var content = KitDataPaths.Source(_clips.Asset, FlipbookJson.ResourcePath);

            // 欄が空でも絵を入れたクリップは既定の速さで流せるので、data が無いことは知らせない。
            _specs = ContentSourceReader.ReadOr(content, FlipbookJson.Parse, FlipbookJson.DefaultClips, (problem, detail) =>
            {
                if (problem == ContentSourceProblem.Rejected)
                {
                    Debug.LogError(ContentLog.SourceRejected(LogTag, detail), this);
                }
            });
        }
    }
}
