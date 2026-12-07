using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public static class MinimalTextKeys
    {
        public const string Health = "minimal.hud.health";
        public const string Targets = "minimal.hud.targets";
        public const string Time = "minimal.hud.time";
        public const string Item = "minimal.hud.item";
        public const string Record = "minimal.hud.record";
        public const string Best = "minimal.hud.best";
        public const string BestNone = "minimal.hud.best.none";
        public const string Controls = "minimal.hint.controls";
        public const string Language = "minimal.hint.language";
        public const string Rebind = "minimal.hint.rebind";
        public const string RebindWaiting = "minimal.rebind.waiting";
        public const string Restart = "minimal.hint.restart";
        public const string Won = "minimal.result.won";
        public const string TimeUp = "minimal.result.timeUp";
        public const string Died = "minimal.result.died";
        public const string Broken = "minimal.notice.broken";
        public const string Fell = "minimal.notice.fell";
        public const string LoadFailed = "minimal.error.load";
        public const string Attack = "minimal.hud.attack";
        public const string Mute = "minimal.hint.mute";
        public const string MuteOn = "minimal.mute.on";
        public const string MuteOff = "minimal.mute.off";
        public const string Spared = "minimal.notice.spared";

        // 複数形の文の元のキー。表には PluralRules.KeyOf で作る .one と .other を置く。
        public const string TargetsLeft = "minimal.hud.targetsLeft";

        public const string Clock = "minimal.hud.clock";
        public const string ColorVision = "minimal.hint.colorVision";
        public const string ColorVisionNone = "minimal.colorVision.none";
        public const string ColorVisionProtan = "minimal.colorVision.protan";
        public const string ColorVisionDeutan = "minimal.colorVision.deutan";
        public const string ColorVisionTritan = "minimal.colorVision.tritan";
        public const string Paused = "minimal.pause.title";
        public const string PausedFocusLost = "minimal.pause.cause.focusLost";
        public const string PausedAppSuspended = "minimal.pause.cause.appSuspended";
        public const string PausedControllerLost = "minimal.pause.cause.controllerLost";
        public const string PauseResume = "minimal.pause.resume";
        public const string ConsentHeader = "minimal.consent.header";
        public const string ConsentPrompt = "minimal.consent.prompt";
        public const string ConsentRequired = "minimal.consent.required";
        public const string ConsentOptional = "minimal.consent.optional";
        public const string ConsentStatus = "minimal.hud.consent";
        public const string ConsentOn = "minimal.consent.on";
        public const string ConsentOff = "minimal.consent.off";
        public const string Challenge = "minimal.hud.challenge";
        public const string ChallengeDone = "minimal.hud.challenge.done";
        public const string ChallengeNone = "minimal.hud.challenge.none";
        public const string Supporter = "minimal.hud.supporter";
        public const string Owned = "minimal.platform.owned";
        public const string NotOwned = "minimal.platform.notOwned";
        public const string Presence = "minimal.hud.presence";
        public const string PresencePlaying = MinimalPlatform.PresencePlayingKey;
        public const string PresenceEnded = MinimalPlatform.PresenceEndedKey;
        public const string LoadingHint = "minimal.loading.hint";
        public const string StorySpeakerGuide = "minimal.story.speaker.guide";
        public const string StoryOverview = "minimal.story.overview";
        public const string StoryTargets = "minimal.story.targets";
        public const string StoryFriend = "minimal.story.friend";
        public const string StoryPlayer = "minimal.story.player";
        public const string StoryAsk = "minimal.story.ask";
        public const string StoryChoiceReady = "minimal.story.choice.ready";
        public const string StoryChoiceWait = "minimal.story.choice.wait";
        public const string StoryCalm = "minimal.story.calm";
        public const string StoryCheer = "minimal.story.cheer";
        public const string StoryControls = "minimal.story.controls";
        public const string StoryOn = "minimal.story.on";
        public const string StoryOff = "minimal.story.off";
        public const string StorySkippingRead = "minimal.story.skipping.read";
        public const string StorySkippingAll = "minimal.story.skipping.all";
        public const string StoryChoose = "minimal.story.choose";
        public const string StoryOption = "minimal.story.option";
        public const string StoryOptionSelected = "minimal.story.option.selected";
        public const string Stats = "minimal.hud.stats";
        public const string Equipped = "minimal.hud.equipped";
        public const string EquippedNone = "minimal.equipment.none";
        public const string Carrying = "minimal.hud.carrying";
        public const string CarryingNone = "minimal.hud.carrying.none";
        public const string Separator = "minimal.hud.separator";
        public const string Recipe = "minimal.hud.recipe";
        public const string Material = "minimal.hud.material";
        public const string Crafting = "minimal.hud.crafting";
        public const string Codex = "minimal.hud.codex";
        public const string Explored = "minimal.hud.explored";
        public const string Travel = "minimal.hud.travel";
        public const string TravelNone = "minimal.hud.travel.none";
        public const string NoticeEquipped = "minimal.notice.equipped";
        public const string NoticeUnequipped = "minimal.notice.unequipped";
        public const string NoticeEquipNone = "minimal.notice.equipNone";
        public const string NoticeEquipFull = "minimal.notice.equipFull";
        public const string NoticeCrafted = "minimal.notice.crafted";
        public const string NoticeCraftStarted = "minimal.notice.craftStarted";
        public const string NoticeCraftMissing = "minimal.notice.craftMissing";
        public const string NoticeCraftNoRoom = "minimal.notice.craftNoRoom";
        public const string NoticeCraftBusy = "minimal.notice.craftBusy";
        public const string NoticeCraftNone = "minimal.notice.craftNone";
        public const string NoticeCodexNew = "minimal.notice.codexNew";
        public const string NoticeCodexComplete = "minimal.notice.codexComplete";
        public const string NoticeTravelFound = "minimal.notice.travelFound";
        public const string NoticeTraveled = "minimal.notice.traveled";
        public const string NoticeTravelNone = "minimal.notice.travelNone";
        public const string NoticeTravelBlocked = "minimal.notice.travelBlocked";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Health,
            Targets,
            Time,
            Item,
            Record,
            Best,
            BestNone,
            Controls,
            Language,
            Rebind,
            RebindWaiting,
            Restart,
            Won,
            TimeUp,
            Died,
            Broken,
            Fell,
            LoadFailed,
            Attack,
            Mute,
            MuteOn,
            MuteOff,
            Spared,
            PluralRules.KeyOf(TargetsLeft, PluralCategory.One),
            PluralRules.KeyOf(TargetsLeft, PluralCategory.Other),
            Clock,
            ColorVision,
            ColorVisionNone,
            ColorVisionProtan,
            ColorVisionDeutan,
            ColorVisionTritan,
            Paused,
            PausedFocusLost,
            PausedAppSuspended,
            PausedControllerLost,
            PauseResume,
            ConsentHeader,
            ConsentPrompt,
            ConsentRequired,
            ConsentOptional,
            ConsentStatus,
            ConsentOn,
            ConsentOff,
            Challenge,
            ChallengeDone,
            ChallengeNone,
            Supporter,
            Owned,
            NotOwned,
            Presence,
            PresencePlaying,
            PresenceEnded,
            LoadingHint,
            StorySpeakerGuide,
            StoryOverview,
            StoryTargets,
            StoryFriend,
            StoryPlayer,
            StoryAsk,
            StoryChoiceReady,
            StoryChoiceWait,
            StoryCalm,
            StoryCheer,
            StoryControls,
            StoryOn,
            StoryOff,
            StorySkippingRead,
            StorySkippingAll,
            StoryChoose,
            StoryOption,
            StoryOptionSelected,
            Stats,
            Equipped,
            EquippedNone,
            Carrying,
            CarryingNone,
            Separator,
            Recipe,
            Material,
            Crafting,
            Codex,
            Explored,
            Travel,
            TravelNone,
            NoticeEquipped,
            NoticeUnequipped,
            NoticeEquipNone,
            NoticeEquipFull,
            NoticeCrafted,
            NoticeCraftStarted,
            NoticeCraftMissing,
            NoticeCraftNoRoom,
            NoticeCraftBusy,
            NoticeCraftNone,
            NoticeCodexNew,
            NoticeCodexComplete,
            NoticeTravelFound,
            NoticeTraveled,
            NoticeTravelNone,
            NoticeTravelBlocked,
        };

        // 飛ばしていなければ null を返し、行を出さない。
        public static string StorySkippingKey(MessageSkipMode skip)
        {
            switch (skip)
            {
                case MessageSkipMode.ReadOnly:
                    return StorySkippingRead;
                case MessageSkipMode.All:
                    return StorySkippingAll;
                default:
                    return null;
            }
        }

        // 着けたか外したかは結果だけでは分からないので、呼ぶ側が今の中身を渡す。
        public static string EquipNoticeKey(EquipmentResult result, bool wearing)
        {
            switch (result)
            {
                case EquipmentResult.Done:
                    return wearing ? NoticeEquipped : NoticeUnequipped;
                case EquipmentResult.InventoryFull:
                    return NoticeEquipFull;
                default:
                    return NoticeEquipNone;
            }
        }

        public static string CraftNoticeKey(CraftResult result)
        {
            switch (result)
            {
                case CraftResult.Crafted:
                    return NoticeCrafted;
                case CraftResult.Started:
                    return NoticeCraftStarted;
                case CraftResult.MissingMaterials:
                    return NoticeCraftMissing;
                case CraftResult.NoRoom:
                    return NoticeCraftNoRoom;
                case CraftResult.Busy:
                    return NoticeCraftBusy;
                default:
                    return NoticeCraftNone;
            }
        }

        public static string TravelNoticeKey(FastTravelRefusal refusal)
        {
            switch (refusal)
            {
                case FastTravelRefusal.None:
                    return NoticeTraveled;
                case FastTravelRefusal.Blocked:
                    return NoticeTravelBlocked;
                default:
                    return NoticeTravelNone;
            }
        }

        public static string OutcomeKey(MinimalOutcome outcome)
        {
            switch (outcome)
            {
                case MinimalOutcome.Won:
                    return Won;
                case MinimalOutcome.TimeUp:
                    return TimeUp;
                case MinimalOutcome.Died:
                    return Died;
                default:
                    return null;
            }
        }

        public static string ColorVisionKey(ColorVisionMode mode)
        {
            switch (mode)
            {
                case ColorVisionMode.None:
                    return ColorVisionNone;
                case ColorVisionMode.Protan:
                    return ColorVisionProtan;
                case ColorVisionMode.Deutan:
                    return ColorVisionDeutan;
                case ColorVisionMode.Tritan:
                    return ColorVisionTritan;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "not a color vision mode");
            }
        }

        public static string PauseCauseKey(AutoPauseCause cause)
        {
            switch (cause)
            {
                case AutoPauseCause.FocusLost:
                    return PausedFocusLost;
                case AutoPauseCause.AppSuspended:
                    return PausedAppSuspended;
                case AutoPauseCause.ControllerLost:
                    return PausedControllerLost;
                default:
                    throw new ArgumentOutOfRangeException(nameof(cause), cause, "not an auto pause cause");
            }
        }
    }
}
