namespace Shooter.Runtime
{
    // 伏せは CharacterPoseInput に無く、ネット対戦の本体の部品は Shooter.Runtime から参照できないので、受け取った姿勢の伏せはこの形で読む。
    public interface ICharacterProneSource
    {
        bool IsProne { get; }
    }
}
