using GameKit.Core;

namespace Rpg.Core
{
    // 書かない属性は 1 倍で受ける。0 で効かない、1 より大きければ弱点になる。
    public sealed class ElementRate
    {
        public ElementRate(string elementId, float rate)
        {
            ElementId = SpecLists.Id(elementId, nameof(elementId));
            Rate = SpecGuard.NonNegativeFinite(rate, nameof(rate));
        }

        public string ElementId { get; }

        public float Rate { get; }
    }
}
