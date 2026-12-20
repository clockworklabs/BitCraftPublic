using RishUI;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EntityDescription : RishElement<EntityDescriptionProps>
    {
        protected override Element Render()
        {
            return VStack.Create(
                gap: 2,
                className: "text-center",
                children: new Children
                {
                    Props.description.IsEmpty
                        ? Element.Null
                        : P.Create(text: Props.description, enableRichText: true, parseEscapeSequences: true),
                    Props.requirements,
                    Props.instructions.IsEmpty
                        ? Element.Null
                        : P.Create(
                            className: new ClassName
                            {
                                "text-mud",
                                "dm-text-yellow"
                            },
                            text: Props.instructions),
                    Props is { durability: not null, maxDurability: not null }
                        ? P.Create(className: "text-azure--5", text: $"Durability {{0}}% ({{1}}/{{2}})|~{(float)Props.durability.Value/Props.maxDurability.Value * 100f:0.0}|~{Props.durability.Value}|~{Props.maxDurability.Value}")
                        : Element.Null
                });
        }
    }

    [RishValueType]
    public struct EntityDescriptionProps
    {
        public RishString description;
        public Children requirements;
        public RishString instructions;
        public int? durability;
        public int? maxDurability;
    }
}