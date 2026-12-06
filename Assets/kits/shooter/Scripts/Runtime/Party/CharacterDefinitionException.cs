using System;

namespace Shooter.Runtime
{
    public sealed class CharacterDefinitionException : Exception
    {
        public CharacterDefinitionException(string message)
            : base(message)
        {
        }

        public CharacterDefinitionException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
