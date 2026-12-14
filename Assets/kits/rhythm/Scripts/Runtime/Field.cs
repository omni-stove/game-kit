using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rhythm.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rhythm.Runtime
{
    // レーンを XY の面に縦に並べ、判定線を y = 0 に置いて -Z から正射影のカメラで映す。ノーツは奥 (+Y) から判定線へ降りてくる。
    // ノーツの位置は曲の拍から毎回出し直し、フレームごとに動かした量を足さない。止めて戻しても、拍が同じなら同じ所に描くため。
    // ノーツの GameObject は見えている数だけを使い回し、譜面のノーツの数だけ作らない。
    // 当たり (Collider) を持たせないのは、判定の正本を Game の 1 か所にするため。
    public sealed class Field : MonoBehaviour
    {
        public const string FieldName = "Field";
        public const string LaneNamePrefix = "Lane";
        public const string JudgeLineName = "JudgeLine";
        public const string NotesName = "Notes";
        public const string NoteName = "Note";
        public const string HeadName = "Head";
        public const string BandName = "Band";
        public const string BodyName = "Body";

        public const float CameraDistance = 10f;

        // 奥行きは重なりの順だけを決める。カメラに近い (小さい) ほど手前に描かれる。
        public const float LaneDepth = 1f;
        public const float JudgeLineDepth = 0.5f;
        public const float BandDepth = 0.2f;
        public const float HeadDepth = 0f;

        // レーンの幅に対する、描く幅の割合。隣のレーンと間を空けて見分けやすくする。
        public const float LaneFill = 0.94f;
        public const float NoteFill = 0.86f;
        public const float BandFill = 0.5f;

        // ノーツの高さに対する、判定線の太さの割合。
        public const float JudgeLineRatio = 0.3f;

        // 叩き損ねたノーツは判定線を越えてもすぐに消さず、レーンの長さのこの割合だけ下へ流してから消す。外れたことを目で追えるようにするため。
        public const float PassLength = 0.15f;

        // 仮の形の色。差し替えたプレハブには付けない。
        public static readonly Color LaneColor = new Color(0.08f, 0.08f, 0.12f);
        public static readonly Color JudgeLineColor = new Color(0.95f, 0.95f, 1f);
        public static readonly Color NoteColor = new Color(0.35f, 0.8f, 1f);
        public static readonly Color HoldingColor = new Color(1f, 0.85f, 0.35f);
        public static readonly Color MissColor = new Color(0.4f, 0.4f, 0.45f);
        public static readonly Color BandColor = new Color(0.25f, 0.55f, 0.75f);

        private readonly List<NotePiece> _pool = new List<NotePiece>();
        private readonly Dictionary<int, NotePiece> _shown = new Dictionary<int, NotePiece>();
        private readonly Dictionary<string, int> _indexById = new Dictionary<string, int>(StringComparer.Ordinal);

        private Look _look;
        private Game _game;
        private Chart _chart;
        private float _scrollSpeed;
        private int _laneCount;
        private float _laneWidth;
        private float _laneLength;
        private float _noteHeight;
        private Transform[] _lanes;
        private Transform _judgeLine;
        private Transform _notes;
        private double[] _headSeconds;
        private double[] _endSeconds;
        private NoteState[] _states;

        // 判定が済んでいない、または判定線の下をまだ流れている最初のノーツ。これより前は二度と描かないので見ない。
        private int _firstLive;

        private enum NoteState
        {
            Waiting,
            Holding,
            Missed,
            Done,
        }

        public int LaneCount => _laneCount;

        public float LaneWidth => _laneWidth;

        public float LaneLength => _laneLength;

        public float NoteHeight => _noteHeight;

        public Transform JudgeLine => _judgeLine;

        // 作ったノーツの GameObject の数。使い回すので、同時に見えた数の最大より増えない。
        public int PoolCount => _pool.Count;

        public int ShownCount => _shown.Count;

        public static Field Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            look ??= new Look();
            var laneWidth = Positive(look.LaneWidth, nameof(Look.LaneWidth));
            var laneLength = Positive(look.LaneLength, nameof(Look.LaneLength));
            var noteHeight = Positive(look.NoteHeight, nameof(Look.NoteHeight));

            var root = new GameObject(FieldName);
            var field = root.AddComponent<Field>();
            field._look = look;
            field._laneCount = game.Spec.LaneCount;
            field._laneWidth = laneWidth;
            field._laneLength = laneLength;
            field._noteHeight = noteHeight;

            var material = look.Material.Asset;
            field._lanes = new Transform[field._laneCount];
            for (var lane = 0; lane < field._laneCount; lane++)
            {
                var body = Body(LaneNamePrefix + lane, root.transform, look.Lane.Asset, LaneColor, material, out _);
                body.localPosition = new Vector3(field.LaneX(lane), laneLength / 2f, LaneDepth);
                body.localScale = Scaled(look.Lane.Asset, new Vector3(laneWidth * LaneFill, laneLength, 1f));
                field._lanes[lane] = body;
            }

            field._judgeLine = Body(JudgeLineName, root.transform, look.JudgeLine.Asset, JudgeLineColor, material, out _);
            field._judgeLine.localPosition = new Vector3(0f, 0f, JudgeLineDepth);
            field._judgeLine.localScale = Scaled(look.JudgeLine.Asset, new Vector3(laneWidth * field._laneCount, noteHeight * JudgeLineRatio, 1f));

            field._notes = new GameObject(NotesName).transform;
            field._notes.SetParent(root.transform, false);
            field.Watch(game);
            return field;
        }

        // ノーツが判定線から何レーン分の長さ上にあるか。0 で判定線に重なり、1 でレーンの奥の端に来る。負なら判定線を越えている。
        // 拍の差でなく秒の差で出すのは、テンポが変わっても tuning.json の scrollSpeed (1 秒に進む長さ) どおりの速さで流すため。
        public static float Distance(Chart chart, double noteBeat, double beat, float scrollSpeed)
        {
            if (chart == null)
            {
                throw new ArgumentNullException(nameof(chart));
            }

            return (float)((chart.Tempo.SecondsAt(noteBeat) - chart.Tempo.SecondsAt(beat)) * scrollSpeed);
        }

        // 正射影の大きさを、レーンと判定線の下を流れる分がまるごと画面に収まるよう縦と横の狭い方に合わせる。画面の縦横比はウィンドウで変わるので毎フレーム呼ぶ。
        public static void Frame(Camera camera, Field field)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            var bottom = field.BottomY;
            var top = field._laneLength + field._noteHeight;
            var width = (field._laneCount * field._laneWidth) + (field._noteHeight * 2f);
            var aspect = camera.aspect > 0f ? camera.aspect : 1f;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max((top - bottom) / 2f, width / 2f / aspect);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = CameraDistance * 2f;
            var center = field.transform.TransformPoint(new Vector3(0f, (top + bottom) / 2f, -CameraDistance));
            camera.transform.SetPositionAndRotation(center, field.transform.rotation);
        }

        public bool Fits(Game game)
        {
            return game != null && game.Spec.LaneCount == _laneCount;
        }

        // やり直しや曲の替わりで新しい Game に替える。レーンと作ったノーツはレーンの数が同じなら作り直さずに使う。
        public void Bind(Game game)
        {
            if (!Fits(game))
            {
                throw new ArgumentException("the game has " + (game == null ? 0 : game.Spec.LaneCount) + " lanes, but this field has " + _laneCount + "; create a new field", nameof(game));
            }

            Watch(game);
        }

        public float LaneX(int lane)
        {
            if (lane < 0 || lane >= _laneCount)
            {
                throw new ArgumentOutOfRangeException(nameof(lane), lane, "lane must be between 0 and " + (_laneCount - 1));
            }

            return (lane - ((_laneCount - 1) / 2f)) * _laneWidth;
        }

        public Transform Lane(int lane)
        {
            LaneX(lane);
            return _lanes[lane];
        }

        // 呼ぶ前に Game.Advance で同じ拍まで進めておく。判定が済んだノーツは Game の Judged から知る。
        public void Sync(double beat)
        {
            SpecGuard.Finite(beat, nameof(beat));
            var seconds = _chart.Tempo.SecondsAt(beat);
            var top = _laneLength + _noteHeight;
            var bottom = BottomY;
            var notes = _chart.Notes;

            while (_firstLive < notes.Count && IsGone(_firstLive, seconds, bottom))
            {
                _firstLive++;
            }

            _shown.Clear();
            var used = 0;
            for (var index = _firstLive; index < notes.Count; index++)
            {
                var headY = Y(_headSeconds[index], seconds);
                if (headY > top)
                {
                    // ノーツは拍の順に並び、秒は拍と同じ向きに増えるので、ここから先はどれも奥の端より上にある。
                    break;
                }

                if (IsGone(index, seconds, bottom))
                {
                    continue;
                }

                var state = _states[index];
                var note = notes[index];
                if (state == NoteState.Holding)
                {
                    headY = Mathf.Max(headY, 0f);
                }

                var piece = Acquire(used++);
                piece.Root.localPosition = new Vector3(LaneX(note.Lane), 0f, 0f);
                piece.Head.Transform.localPosition = new Vector3(0f, headY, HeadDepth);
                piece.Head.Tint(state == NoteState.Holding ? HoldingColor : state == NoteState.Missed ? MissColor : NoteColor);

                piece.Band.Transform.gameObject.SetActive(note.IsHold);
                if (note.IsHold)
                {
                    // 帯の終わりはレーンの奥の端で止め、レーンの外へはみ出して描かない。
                    var tailY = Mathf.Max(Mathf.Min(Y(_endSeconds[index], seconds), _laneLength), headY);
                    piece.Band.Transform.localPosition = new Vector3(0f, (headY + tailY) / 2f, BandDepth);
                    piece.Band.Size(new Vector3(_laneWidth * BandFill, tailY - headY, 1f));
                    piece.Band.Tint(state == NoteState.Missed ? MissColor : BandColor);
                }

                _shown[index] = piece;
            }

            for (var i = used; i < _pool.Count; i++)
            {
                _pool[i].Root.gameObject.SetActive(false);
            }
        }

        // 見えているノーツの頭と、長押しなら帯を返す。見えていなければ false。
        public bool TryGetNote(string noteId, out Transform head, out Transform band)
        {
            head = null;
            band = null;
            if (noteId == null || !_indexById.TryGetValue(noteId, out var index) || !_shown.TryGetValue(index, out var piece))
            {
                return false;
            }

            head = piece.Head.Transform;
            band = _chart.Notes[index].IsHold ? piece.Band.Transform : null;
            return true;
        }

        private float BottomY => -(_laneLength * PassLength) - _noteHeight;

        private void OnDestroy()
        {
            Unwatch();
        }

        private void Watch(Game game)
        {
            Unwatch();
            _game = game;
            _chart = game.Chart;
            _scrollSpeed = game.Spec.ScrollSpeed;

            var notes = _chart.Notes;
            _headSeconds = new double[notes.Count];
            _endSeconds = new double[notes.Count];
            _states = new NoteState[notes.Count];
            _indexById.Clear();
            for (var i = 0; i < notes.Count; i++)
            {
                _headSeconds[i] = _chart.SecondsOf(notes[i]);
                _endSeconds[i] = _chart.EndSecondsOf(notes[i]);
                _indexById[notes[i].Id] = i;
            }

            _firstLive = 0;
            _shown.Clear();
            foreach (var piece in _pool)
            {
                piece.Root.gameObject.SetActive(false);
            }

            // 途中まで進んだ Game を渡されても、済んだ判定のノーツを描かないよう今までの判定を読み直す。
            foreach (var judgment in game.Judgments)
            {
                OnJudged(judgment);
            }

            _game.Judged += OnJudged;
        }

        private void Unwatch()
        {
            if (_game != null)
            {
                _game.Judged -= OnJudged;
                _game = null;
            }
        }

        private void OnJudged(Judgment judgment)
        {
            if (!_indexById.TryGetValue(judgment.NoteId, out var index))
            {
                return;
            }

            var state = _states[index];
            if (judgment.Part == NotePart.Head)
            {
                _states[index] = judgment.IsMiss ? NoteState.Missed : _chart.Notes[index].IsHold ? NoteState.Holding : NoteState.Done;
            }
            else if (state != NoteState.Missed)
            {
                _states[index] = NoteState.Done;
            }
        }

        private bool IsGone(int index, double seconds, float bottom)
        {
            return _states[index] == NoteState.Done || Y(_endSeconds[index], seconds) < bottom;
        }

        private float Y(double noteSeconds, double seconds)
        {
            return (float)((noteSeconds - seconds) * _scrollSpeed) * _laneLength;
        }

        private NotePiece Acquire(int index)
        {
            if (index < _pool.Count)
            {
                var reused = _pool[index];
                reused.Root.gameObject.SetActive(true);
                return reused;
            }

            var root = new GameObject(NoteName + index).transform;
            root.SetParent(_notes, false);
            var material = _look.Material.Asset;
            var head = new PieceBody(Body(HeadName, root, _look.Note.Asset, NoteColor, material, out var headTint), _look.Note.Asset, headTint);
            head.Size(new Vector3(_laneWidth * NoteFill, _noteHeight, 1f));
            var band = new PieceBody(Body(BandName, root, _look.HoldBand.Asset, BandColor, material, out var bandTint), _look.HoldBand.Asset, bandTint);
            var piece = new NotePiece(root, head, band);
            _pool.Add(piece);
            return piece;
        }

        private static Transform Body(string name, Transform parent, GameObject prefab, Color color, Material material, out StandInTint tint)
        {
            GameObject body;
            if (prefab != null)
            {
                body = Object.Instantiate(prefab, parent, false);
                body.name = name;
                tint = null;
            }
            else
            {
                body = StandInShapes.Flat(name, parent, StandInShapes.Quad(), color, material);
                tint = body.GetComponent<StandInTint>();
            }

            return body.transform;
        }

        // 差し替えのプレハブが根に持つ大きさは、1 x 1 に対する比として残す。
        private static Vector3 Scaled(GameObject prefab, Vector3 size)
        {
            return prefab != null ? Vector3.Scale(prefab.transform.localScale, size) : size;
        }

        private static float Positive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentException("the look's " + name + " must be a positive finite number, but is " + value, "look");
            }

            return value;
        }

        private sealed class PieceBody
        {
            private readonly Vector3 _baseScale;
            private readonly StandInTint _tint;

            public PieceBody(Transform transform, GameObject prefab, StandInTint tint)
            {
                Transform = transform;
                _baseScale = prefab != null ? prefab.transform.localScale : Vector3.one;
                _tint = tint;
            }

            public Transform Transform { get; }

            public void Size(Vector3 size)
            {
                Transform.localScale = Vector3.Scale(_baseScale, size);
            }

            // 差し替えたプレハブの色はゲームが決めるので、仮の形にだけ色を付ける。
            public void Tint(Color color)
            {
                if (_tint != null)
                {
                    _tint.Color = color;
                }
            }
        }

        private sealed class NotePiece
        {
            public NotePiece(Transform root, PieceBody head, PieceBody band)
            {
                Root = root;
                Head = head;
                Band = band;
            }

            public Transform Root { get; }

            public PieceBody Head { get; }

            public PieceBody Band { get; }
        }
    }
}
