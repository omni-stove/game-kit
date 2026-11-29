namespace GameKit.Core
{
    // ColorPalette と別に持つのは、ColorPalette はプレイヤーが選ぶ色の組で、こちらはプレイヤーの色の見え方だから。
    // 1 型と 2 型を分けるのは、同じ赤と緑の軸でも 1 型は赤が暗く見え、明るさで分けた色の見え方が違うため。
    public enum ColorVisionMode
    {
        None,

        Protan,

        Deutan,

        Tritan,
    }
}
