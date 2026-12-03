namespace Shooter.Runtime
{
    // 段差で見た目の体だけを上下させる部品はゲームごとに違うので、そのずれの合計をこの形で受け取る。
    public interface ICharacterVisualLift
    {
        // 当たり判定の体から見た、見た目の体の上下のずれ (m)。CharacterAnimator.VisualHeightOffset と腰を下げた分も含む。
        float Lift { get; }
    }
}
