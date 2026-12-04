using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ConvertContent : RishElement<ConvertContentProps, ConvertContentState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => EntityDetailPanel.Create(
                title: "Convert",
                children: new Children
                {
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            State.requiredToolId != 0
                                ? ToolRequirement.Create(
                                    id: State.requiredToolId,
                                    tier: State.requiredToolTier)
                                : Element.Null,
                            HStack.Create(
                                className: new ClassName
                                {
                                    "mt-2",
                                    "align-items-center",
                                },
                                gap: 2,
                                children: new Children
                                {
                                    VStack.Create(
                                        className: new ClassName
                                        {
                                            "flex-basis-50",
                                            "align-items-center"
                                        },
                                        gap: 3,
                                        children: new Children
                                        {
                                            H6.Create(text: "Materials Required"),
                                            HStack.Create(
                                                gap: 1,
                                                children: State.inputs)
                                        }),
                                    VStack.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "align-items-center",
                                        },
                                        children: new Children
                                        {
                                            FlexibleRTL.Create(
                                                className: "flex-grow-1",
                                                vertical: true),
                                            Icon.Create(
                                                size: 3,
                                                symbol: BasicIcons.ArrowRight),
                                            FlexibleRTL.Create(
                                                className: "flex-grow-1",
                                                vertical: true),
                                        }),
                                    VStack.Create(
                                        className: new ClassName
                                        {
                                            "flex-basis-50",
                                            "align-items-center"
                                        },
                                        gap: 3,
                                        children: new Children
                                        {
                                            H6.Create(text: "Output"),
                                            State.output
                                        }),
                                })
                        })
                });

            private void InitState()
            {
                var itemConversionRecipeDesc = ItemConversionRecipeDesc.Get(Props.itemConversionRecipeDescId);

                SetRequiredToolId(itemConversionRecipeDesc.RequiredEquipmentId);
                SetRequiredToolTier(itemConversionRecipeDesc.RequiredEquipmentTier);

                using (ManagedContext.New())
                {
                    var inputs = new Children();

                    foreach (var itemStack in itemConversionRecipeDesc.InputItems)
                    {
                        inputs.Add(CreateEntityInstance(itemStack));
                    }

                    var output = CreateEntityInstance(itemConversionRecipeDesc.OutputItem);

                    SetInputs(inputs);
                    SetOutput(output);
                }
            }

            [RequiresManagedContext]
            private Element CreateEntityInstance(ItemStack itemStack) => EntityInstance.Create(
                type: itemStack.ItemType == ItemType.Item ? EntityType.Item : EntityType.Cargo,
                id: itemStack.ItemId,
                quantity: itemStack.Quantity,
                selectable: itemStack.ItemId != Props.entityId || !Props.entityType.IsEqualTo(itemStack.ItemType),
                clickAction: OnEntityClicked);

            private void OnEntityClicked(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct ConvertContentProps
        {
            public EntityType entityType;
            public int entityId;
            public int itemConversionRecipeDescId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ConvertContentState
        {
            public int requiredToolId;
            public int requiredToolTier;
            public Children inputs;
            public Element output;
        }
    }
}