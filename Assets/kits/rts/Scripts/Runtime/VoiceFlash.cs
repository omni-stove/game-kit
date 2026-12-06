using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace Rts.Runtime
{
    // 声の命令が決まったときに、命令を受けた物と行き先を地図とミニマップで点滅させる。
    // 輪は持ち主の駒の子にして一緒に動かし、行き先の印は盤 (BattleStage) の子にして、試合を作り直すと盤と一緒に消えるようにする。
    // ミニマップは毎刻み塗り直されるので、点滅の間だけ塗り直した後に重ね、終わったら塗り直して消す。
    public sealed class VoiceFlash : IDisposable
    {
        public const string RootName = "VoiceFlash";
        public const string RingNamePrefix = "VoiceFlashRing";
        public const string MarkName = "VoiceFlashMark";
        public const string ShapeName = "Shape";
        public const float RingThickness = 0.03f;
        public const float RingPadding = 0.3f;
        public const float MarkSize = 1.4f;

        public static readonly Color FlashColor = new Color(1f, 0.95f, 0.35f);

        private readonly List<Flashed> _flashed = new List<Flashed>();
        private readonly List<Cell> _cells = new List<Cell>();
        private readonly GameObject _prefab;
        private readonly Material _material;

        private GameObject _root;
        private GameObject _mark;
        private MapPoint? _target;
        private float _seconds;
        private float _blinkSeconds;
        private float _elapsed;

        // prefab は横 (x・z) を 1 にした輪。空なら仮の板を作る。
        public VoiceFlash(GameObject prefab = null, Material material = null)
        {
            _prefab = prefab;
            _material = material;
        }

        public bool IsActive => _seconds > 0f && _elapsed < _seconds;

        // 点滅の明るい側にいるか。
        public bool IsLit => IsActive && (_blinkSeconds <= 0f || Mathf.Repeat(_elapsed, _blinkSeconds * 2f) < _blinkSeconds);

        public MapPoint? Target => _target;

        public IReadOnlyList<int> Ids
        {
            get
            {
                var ids = new int[_flashed.Count];
                for (var i = 0; i < ids.Length; i++)
                {
                    ids[i] = _flashed[i].Id;
                }

                return ids;
            }
        }

        public GameObject Mark => _mark;

        // ids はユニットか建物の Id。前の点滅は消して始め直す。
        public void Begin(BattleStage stage, Game game, IReadOnlyList<int> ids, MapPoint? target, float seconds, float blinkSeconds)
        {
            _ = stage ?? throw new ArgumentNullException(nameof(stage));
            _ = game ?? throw new ArgumentNullException(nameof(game));
            _ = ids ?? throw new ArgumentNullException(nameof(ids));
            Clear();
            if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
            {
                return;
            }

            _seconds = seconds;
            _blinkSeconds = float.IsNaN(blinkSeconds) || float.IsInfinity(blinkSeconds) ? 0f : Mathf.Max(0f, blinkSeconds);
            _elapsed = 0f;
            _target = target;
            EnsureRoot(stage);

            foreach (var id in ids)
            {
                Transform host;
                float size;
                if (game.TryFindUnit(id, out var unit) && stage.TryFindUnit(id, out host))
                {
                    size = (unit.Spec.Radius + RingPadding) * 2f;
                }
                else if (game.TryFindBuilding(id, out var building) && stage.TryFindBuilding(id, out host))
                {
                    size = Mathf.Max(building.Spec.Width, building.Spec.Height) + (RingPadding * 2f);
                }
                else
                {
                    continue;
                }

                var ring = Ring(RingNamePrefix + id, host);
                ring.transform.localPosition = new Vector3(0f, RingThickness * 0.5f, 0f);
                ring.transform.localScale = new Vector3(size, 1f, size);
                _flashed.Add(new Flashed(id, ring));
            }

            if (target.HasValue)
            {
                _mark = Ring(MarkName, _root.transform);
                _mark.transform.localPosition = stage.Frame.ToWorld(target.Value, RingThickness * 0.5f);
                _mark.transform.localScale = new Vector3(MarkSize, 1f, MarkSize);
            }

            Show(true);
        }

        // 経った秒を進め、点滅の明るさを地図とミニマップに出す。終わった刻みに true を返す。
        public bool Step(float deltaSeconds, StandardMatch match, string factionId, Minimap minimap)
        {
            if (!IsActive)
            {
                return false;
            }

            _elapsed += Mathf.Max(0f, deltaSeconds);
            var lit = IsLit;
            Show(lit);
            if (minimap?.Texture != null && match != null)
            {
                minimap.Repaint(match, factionId);
                if (lit)
                {
                    Overlay(minimap, match.Game);
                }
            }

            if (IsActive)
            {
                return false;
            }

            Clear();
            return true;
        }

        public void Clear()
        {
            foreach (var flashed in _flashed)
            {
                Destroy(flashed.Ring);
            }

            _flashed.Clear();
            Destroy(_mark);
            _mark = null;
            _target = null;
            _seconds = 0f;
            _elapsed = 0f;
        }

        public void Dispose()
        {
            Clear();
            Destroy(_root);
            _root = null;
        }

        // 画素は Minimap と同じく左下から行ごとに並ぶ。マップの外のマスは塗らない。
        public static void Paint(Color32[] pixels, int width, int height, IEnumerable<Cell> cells, Color32 color)
        {
            _ = pixels ?? throw new ArgumentNullException(nameof(pixels));
            _ = cells ?? throw new ArgumentNullException(nameof(cells));
            if (pixels.Length != width * height)
            {
                throw new ArgumentException("pixels must hold one pixel per cell (" + (width * height) + ")", nameof(pixels));
            }

            foreach (var cell in cells)
            {
                if (cell.X >= 0 && cell.Y >= 0 && cell.X < width && cell.Y < height)
                {
                    pixels[Minimap.PixelIndex(width, height, cell)] = color;
                }
            }
        }

        // 行き先は、遠くからでも見つかるよう、マスの上下左右も塗る。
        public List<Cell> Cells(Game game)
        {
            _ = game ?? throw new ArgumentNullException(nameof(game));
            _cells.Clear();
            foreach (var flashed in _flashed)
            {
                if (game.TryFindUnit(flashed.Id, out var unit))
                {
                    if (unit.Alive)
                    {
                        _cells.Add(Cell.Containing(unit.Position));
                    }
                }
                else if (game.TryFindBuilding(flashed.Id, out var building) && building.Alive)
                {
                    for (var y = building.Cell.Y; y < building.Cell.Y + building.Spec.Height; y++)
                    {
                        for (var x = building.Cell.X; x < building.Cell.X + building.Spec.Width; x++)
                        {
                            _cells.Add(new Cell(x, y));
                        }
                    }
                }
            }

            if (_target.HasValue)
            {
                var center = Cell.Containing(_target.Value);
                _cells.Add(center);
                _cells.Add(new Cell(center.X - 1, center.Y));
                _cells.Add(new Cell(center.X + 1, center.Y));
                _cells.Add(new Cell(center.X, center.Y - 1));
                _cells.Add(new Cell(center.X, center.Y + 1));
            }

            return _cells;
        }

        // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
        private static void Destroy(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        private void Overlay(Minimap minimap, Game game)
        {
            var texture = minimap.Texture;
            var pixels = texture.GetPixels32();
            Paint(pixels, texture.width, texture.height, Cells(game), FlashColor);
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        private void Show(bool lit)
        {
            foreach (var flashed in _flashed)
            {
                if (flashed.Ring != null)
                {
                    flashed.Ring.SetActive(lit);
                }
            }

            if (_mark != null)
            {
                _mark.SetActive(lit);
            }
        }

        private void EnsureRoot(BattleStage stage)
        {
            if (_root != null && _root.transform.parent == stage.transform)
            {
                return;
            }

            Destroy(_root);
            _root = new GameObject(RootName);
            _root.transform.SetParent(stage.transform, false);
        }

        private GameObject Ring(string name, Transform parent)
        {
            GameObject ring;
            if (_prefab != null)
            {
                ring = Object.Instantiate(_prefab, parent, false);
                ring.name = name;
                return ring;
            }

            ring = new GameObject(name);
            ring.transform.SetParent(parent, false);
            StandInShapes.Box(ShapeName, ring.transform, new Vector3(1f, RingThickness, 1f), FlashColor, _material);
            return ring;
        }

        private readonly struct Flashed
        {
            public Flashed(int id, GameObject ring)
            {
                Id = id;
                Ring = ring;
            }

            public int Id { get; }

            public GameObject Ring { get; }
        }
    }
}
