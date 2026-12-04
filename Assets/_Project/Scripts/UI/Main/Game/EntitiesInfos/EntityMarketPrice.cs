using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class EntityMarketPrice : RishElement<EntityMarketPriceProps>
    {
        protected override Element Render()
        {
            return HStack.Create(
                gap: 1,
                children: new Children
                {
                    Image.Create(spriteAddress: ""),
                    P.Create(
                        className: new ClassName
                        {
                            "text-right",
                            "flex-grow-1"
                        },
                        text: $"{Props.price}")
                });
        }
    }

    [RishValueType]
    public struct EntityMarketPriceProps
    {
        public int price;
    }
}