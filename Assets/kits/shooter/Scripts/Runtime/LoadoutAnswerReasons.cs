using Shooter.Core;

namespace Shooter.Runtime
{
    // ILoadoutSelect.ShowAnswer に渡す、断られた理由の文言のキー。文にするのは UI (Demo の LoadoutFormat) で、ゲーム進行は英文を画面へ渡さない。
    public static class LoadoutAnswerReasons
    {
        public const string NotConnected = "loadout.reason.notConnected";

        // 理由を分けない断り。サーバーの英語の自由文 (LoadoutAnswerMessage.Reason) はログ (LoadoutChoiceLog.Answer) にだけ残す。
        public const string RejectedByServer = "loadout.reason.rejectedByServer";

        public const string NoCatalog = "loadout.reason.noCatalog";

        public const string NoWeapons = "loadout.reason.noWeapons";

        public const string WrongWeaponCount = "loadout.reason.wrongWeaponCount";

        public const string MissingWeapon = "loadout.reason.missingWeapon";

        public const string UnknownWeapon = "loadout.reason.unknownWeapon";

        public const string CategoryNotAccepted = "loadout.reason.categoryNotAccepted";

        public const string DuplicateWeapon = "loadout.reason.duplicateWeapon";

        public const string WrongAbilityCount = "loadout.reason.wrongAbilityCount";

        public const string AbilityNotOffered = "loadout.reason.abilityNotOffered";

        public const string DuplicateAbility = "loadout.reason.duplicateAbility";

        public static string KeyOf(LoadoutRejection rejection)
        {
            switch (rejection)
            {
                case LoadoutRejection.None:
                    return null;
                case LoadoutRejection.NoCatalog:
                    return NoCatalog;
                case LoadoutRejection.NoWeapons:
                    return NoWeapons;
                case LoadoutRejection.WrongWeaponCount:
                    return WrongWeaponCount;
                case LoadoutRejection.MissingWeapon:
                    return MissingWeapon;
                case LoadoutRejection.UnknownWeapon:
                    return UnknownWeapon;
                case LoadoutRejection.CategoryNotAccepted:
                    return CategoryNotAccepted;
                case LoadoutRejection.DuplicateWeapon:
                    return DuplicateWeapon;
                case LoadoutRejection.WrongAbilityCount:
                    return WrongAbilityCount;
                case LoadoutRejection.AbilityNotOffered:
                    return AbilityNotOffered;
                case LoadoutRejection.DuplicateAbility:
                    return DuplicateAbility;
                default:
                    return RejectedByServer;
            }
        }
    }
}
