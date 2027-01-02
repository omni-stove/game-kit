using System.Collections.Generic;
using Adv.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    public sealed partial class Bootstrap
    {
        private InvestigationView _investigationView;
        private bool _investigationShown;

        // 今の調査の段階。調査でない段階では null
        public InvestigationRun Investigation { get; private set; }

        // カーソルが指している、InvestigationRun.Spots の中の番号。調べる所が無ければ -1
        public int PointedSpot { get; private set; } = -1;

        public InvestigationView InvestigationView
        {
            get
            {
                if (_investigationView == null)
                {
                    _investigationView = StandIns.CreateOrPrefab<InvestigationView, StandInInvestigationView>(_investigationPrefab, transform, "Investigation (stand-in)");
                    _investigationView.Hide();
                }

                return _investigationView;
            }
        }

        // マウスやタッチで指すゲームが呼ぶ口。x と y は背景の絵の割合 (左上が原点)。重なった所では上に描く (後に書いた) 所を指す。
        // 指せる所があれば true を返す。調べるのは、続けて Tick に Advance を渡したとき。
        public bool PointAt(float x, float y)
        {
            if (Investigation == null || Script != null || IsMenuOpen || IsPaused)
            {
                return false;
            }

            var spots = Investigation.Spots;
            for (var i = spots.Count - 1; i >= 0; i--)
            {
                if (spots[i].Area.Contains(x, y))
                {
                    if (i != PointedSpot)
                    {
                        PointedSpot = i;
                        Cue(SoundKeys.Cursor);
                        _screensDirty = true;
                        ShowScreens();
                    }

                    return true;
                }
            }

            return false;
        }

        // マウスやタッチで送りを押したフレームに、Tick の代わりに呼ぶ口。x と y は PointAt と同じ割合。
        // 調べる所を選べる間は押した所を指して調べ、どの所でもない所を押したら、指していた所も調べない。ほかの間は送りと同じ。
        public void TickPressAt(float x, float y, float deltaSeconds)
        {
            // ポーズの間とポーズを閉じたフレームは、押した所を指すのも Tick と同じく受けない。
            if (IsPaused || _pauseHeld)
            {
                Tick(null, deltaSeconds);
                return;
            }

            var choosingSpot = Investigation != null && Script == null && !IsMenuOpen && !IsBacklogOpen;
            Tick(!choosingSpot || PointAt(x, y) ? NovelCommand.Advance : (NovelCommand?)null, deltaSeconds);
        }

        private void AttachInvestigation(InvestigationRun run)
        {
            Investigation = run;
            run.ScriptStarted += OnStageScriptStarted;
            run.ScriptFinished += OnInvestigationScriptFinished;
            run.Moved += OnMoved;
            _stage.ShowPlace(run.Place.PlaceId);
            PointedSpot = run.Spots.Count > 0 ? 0 : -1;
            _screensDirty = true;
        }

        private void DetachInvestigation(InvestigationRun run)
        {
            run.ScriptStarted -= OnStageScriptStarted;
            run.ScriptFinished -= OnInvestigationScriptFinished;
            run.Moved -= OnMoved;
            Investigation = null;
            PointedSpot = -1;
            _screensDirty = true;
        }

        private void InvestigationCommand(NovelCommand command)
        {
            switch (command)
            {
                case NovelCommand.Up:
                case NovelCommand.Left:
                    PointNext(-1);
                    break;
                case NovelCommand.Down:
                case NovelCommand.Right:
                    PointNext(1);
                    break;
                case NovelCommand.Advance:
                    ExaminePointed();
                    break;
                case NovelCommand.Menu:
                    OpenMenu(MenuKind.Commands);
                    break;
                case NovelCommand.Present:
                    OpenMenu(MenuKind.Evidence);
                    break;
            }
        }

        // 調べる所は少なく、書いた順に指していけば全部に届くので、画面の上下左右でなく並びの前後へ動かす。
        private void PointNext(int step)
        {
            var count = Investigation.Spots.Count;
            if (count == 0)
            {
                PointedSpot = -1;
                return;
            }

            PointedSpot = MenuFocus.Move(PointedSpot, step, count);
            Cue(SoundKeys.Cursor);
        }

        private void ExaminePointed()
        {
            var run = Investigation;
            var spots = run.Spots;
            if (PointedSpot < 0 || PointedSpot >= spots.Count || !run.IsPlaying || run.IsBusy)
            {
                return;
            }

            // 調べたスクリプトがすぐに終わって段階まで終えても順に読めるよう、調べる前にログを出す。
            var spot = spots[PointedSpot];
            Cue(SoundKeys.Choose);
            Debug.Log(Log.Examined(run.Stage.Id, run.Place.PlaceId, spot.Id), this);
            run.Examine(spot.Id);
        }

        private void MoveTo(string placeId)
        {
            var run = Investigation;
            if (run == null || !run.IsPlaying || run.IsBusy)
            {
                return;
            }

            Cue(SoundKeys.Choose);
            run.MoveTo(placeId);
        }

        private void Ask(string characterId, string topicId)
        {
            var run = Investigation;
            if (run == null || !run.IsPlaying || run.IsBusy)
            {
                return;
            }

            Cue(SoundKeys.Choose);
            Debug.Log(Log.Asked(run.Stage.Id, characterId, topicId), this);
            run.Ask(characterId, topicId);
        }

        private void OnInvestigationScriptFinished(StoryScriptRunner runner)
        {
            OnStageScriptFinished(runner);

            // 調べたスクリプトがフラグを替えると調べられる所が増減するので、指す番号を収め直す。
            if (Investigation != null)
            {
                var count = Investigation.Spots.Count;
                PointedSpot = count == 0 ? -1 : Mathf.Clamp(PointedSpot, 0, count - 1);
            }
        }

        private void OnMoved(InvestigationPlace place)
        {
            Debug.Log(Log.Moved(Investigation.Stage.Id, place.PlaceId), this);
            _stage.ShowPlace(place.PlaceId);
            PointedSpot = Investigation.Spots.Count > 0 ? 0 : -1;
            _screensDirty = true;
        }

        private void ShowInvestigation()
        {
            if (Investigation == null)
            {
                if (_investigationShown && _investigationView != null)
                {
                    _investigationView.Hide();
                }

                _investigationShown = false;
                return;
            }

            InvestigationView.Show(InvestigationScreenNow());
            _investigationShown = true;
        }

        private InvestigationScreen InvestigationScreenNow()
        {
            var run = Investigation;
            var spots = run.Spots;
            var marks = new List<SpotMark>(spots.Count);
            foreach (var spot in spots)
            {
                var area = spot.Area;
                marks.Add(new SpotMark(spot.Id, new Rect(area.X, area.Y, area.Width, area.Height), run.TimesExamined(spot.Id) > 0));
            }

            var place = Content.Catalog.FindPlace(run.Place.PlaceId);
            var name = place != null ? _text.Get(place.NameKey) : string.Empty;
            return new InvestigationScreen(name, marks.AsReadOnly(), PointedSpot, Script != null);
        }
    }
}
