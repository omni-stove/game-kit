using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] PartyTypes =
        {
            typeof(PartyLobby),
            typeof(PartyMember),
            typeof(PartyStage),
            typeof(PartyState),
            typeof(PartyStatus),
            typeof(PartySpec),
            typeof(PartyJson),
        };
    }
}
