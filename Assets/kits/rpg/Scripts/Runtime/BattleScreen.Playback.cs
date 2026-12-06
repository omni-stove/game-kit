using System.Collections.Generic;
using Rpg.Core;

namespace Rpg.Runtime
{
    public sealed partial class BattleScreen
    {
        private readonly List<BattleEvent> _started = new List<BattleEvent>();
        private readonly List<Popup> _popups = new List<Popup>();
        private BattlePlayback _playback = new BattlePlayback(BattleLook.DefaultStepSeconds);

        // 今見せている出来事で動いた者と受けた者。仲間の行と敵の印を付けるのに使う。
        private string _shownActorId = string.Empty;
        private string _shownTargetId = string.Empty;

        public BattlePlayback Playback => _playback;

        public int PopupCount => _popups.Count;

        private void ResetPlayback()
        {
            _playback = new BattlePlayback(_look.StepSeconds);
            _started.Clear();
            _popups.Clear();
            _shownActorId = string.Empty;
            _shownTargetId = string.Empty;
        }

        private void Play(float deltaSeconds)
        {
            _started.Clear();
            _playback.Advance(deltaSeconds, _started);
            Present();
            FinishPlayingIfDone();
        }

        private void SkipEvent()
        {
            _started.Clear();
            _playback.Skip(_started);
            Present();
            FinishPlayingIfDone();
        }

        private void FinishPlayingIfDone()
        {
            if (_playback.IsPlaying || Battle == null)
            {
                return;
            }

            _shownActorId = string.Empty;
            _shownTargetId = string.Empty;
            NextChooser();
            _dirty = true;
        }

        private void Present()
        {
            foreach (var happened in _started)
            {
                Present(happened);
            }

            if (_started.Count > 0)
            {
                _dirty = true;
            }
        }

        // 出来事ごとに文を出し、敵の姿を動かし、数を出して音を鳴らす。
        private void Present(BattleEvent happened)
        {
            _shownActorId = happened.ActorId;
            _shownTargetId = happened.TargetId;
            Message = _text.Format(_keys.Event(happened.Kind), NameOf(happened.ActorId), NameOf(happened.TargetId), UseNameOf(happened.Id), happened.Amount);
            switch (happened.Kind)
            {
                case BattleEventKind.Attacked:
                case BattleEventKind.SkillUsed:
                case BattleEventKind.ItemUsed:
                    if (IsEnemy(happened.ActorId))
                    {
                        _stage.Lunge(happened.ActorId);
                    }

                    ScreenSounds.Play(_audio, _sounds.Attack);
                    break;
                case BattleEventKind.Damaged:
                case BattleEventKind.StatusDamaged:
                    AddPopup(happened.TargetId, happened.Amount, false, happened.Critical);
                    if (IsEnemy(happened.TargetId))
                    {
                        _stage.Shake(happened.TargetId);
                    }

                    ScreenSounds.Play(_audio, _sounds.Hit);
                    break;
                case BattleEventKind.Healed:
                    AddPopup(happened.TargetId, happened.Amount, true, false);
                    ScreenSounds.Play(_audio, _sounds.Heal);
                    break;
                case BattleEventKind.Defeated:
                    if (IsEnemy(happened.TargetId))
                    {
                        _stage.Fall(happened.TargetId);
                    }

                    ScreenSounds.Play(_audio, _sounds.Defeat);
                    break;
                case BattleEventKind.Won:
                    if (_music != null)
                    {
                        _music.Stop();
                    }

                    ScreenSounds.Play(_audio, _sounds.Victory);
                    break;
                case BattleEventKind.LeveledUp:
                    ScreenSounds.Play(_audio, _sounds.LevelUp);
                    break;
            }
        }

        private bool IsEnemy(string battlerId)
        {
            return Battle?.Find(battlerId)?.Side == BattleSide.Troop;
        }

        private void AddPopup(string battlerId, int amount, bool heal, bool critical)
        {
            if (string.IsNullOrEmpty(battlerId))
            {
                return;
            }

            _popups.Add(new Popup(battlerId, amount, heal, critical));
        }

        private void AgePopups(float deltaSeconds)
        {
            if (_popups.Count == 0)
            {
                return;
            }

            var seconds = _look.PopupSeconds;
            for (var i = _popups.Count - 1; i >= 0; i--)
            {
                var popup = _popups[i];
                popup.Age = seconds > 0f ? popup.Age + (deltaSeconds / seconds) : 1f;
                if (popup.Age >= 1f)
                {
                    _popups.RemoveAt(i);
                }
            }

            // 最後の数が消えたフレームにも渡し直し、消えた数を描き残さないようにする。
            _dirty = true;
        }

        private sealed class Popup
        {
            public Popup(string battlerId, int amount, bool heal, bool critical)
            {
                BattlerId = battlerId;
                Amount = amount;
                Heal = heal;
                Critical = critical;
            }

            public string BattlerId { get; }

            public int Amount { get; }

            public bool Heal { get; }

            public bool Critical { get; }

            public float Age { get; set; }
        }
    }
}
