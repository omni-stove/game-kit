namespace Shooter.Core
{
    // サーバーが装備の並びを断った理由。LoadoutAnswerMessage が 1 byte で運ぶので、値の並びを変えずに末尾へ足す
    public enum LoadoutRejection : byte
    {
        None,

        // 理由を分けない断り。知らない理由を受け取った側もこれとして扱う
        Unspecified,

        NoCatalog,

        NoWeapons,

        WrongWeaponCount,

        MissingWeapon,

        UnknownWeapon,

        CategoryNotAccepted,

        DuplicateWeapon,

        WrongAbilityCount,

        AbilityNotOffered,

        DuplicateAbility,
    }
}
