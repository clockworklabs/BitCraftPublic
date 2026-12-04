using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class CompendiumEntity : RishElement<CompendiumEntityProps, CompendiumEntityState>, IMountingListener, IPropsListener
        {
            public CompendiumEntity()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
            }

            void IPropsListener.PropsDidChange() => SetOpacity(UserPrefs.TrackingBackgroundOpacity);
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!TryGetDetails(out var name, out var icon)) return Element.Null;

                return Div.Create(
                    className: "m-3",
                    children: new Children
                    {
                        Square.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "m-n3",
                                $"tint-wine--{Mathf.RoundToInt(State.opacity * 100)}"
                            },
                            radius: 3,
                            children: Image.Create(
                                className: "h-100",
                                spriteAddress: "UI/tracking-container-simple-rtl")),
                        HStack.Create(
                            className: new ClassName
                            {
                                "quest-item-header",
                                "justify-content-between"
                            },
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "text-white",
                                        "align-items-center"
                                    },
                                    gap: 2,
                                    children: new Children
                                    {
                                        Icon.Create(size: 3, symbol: icon),
                                        H6.Create(text: name)
                                    }),
                                Roots.Div.Create(
                                    className: State.showUntrackButton ? string.Empty : "hidden",
                                    children: SmallButton.Create(
                                        context: UIContext.HUD,
                                        icon: BasicIcons.Cross,
                                        action: Sappy.Untrack))
                            })
                    });
            }

            private void OnHoverStart(HoverStartEvent evt) => SetShowUntrackButton(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetShowUntrackButton(false);

            [SapTarget]
            private void Untrack() => CompendiumTrackingState.Clear(Props.entityType, Props.descriptionId);

            private bool TryGetDetails(out RishString name, out string icon)
            {
                switch (Props.entityType)
                {
                    case EntityType.Resource when ResourceDesc.TryGet(Props.descriptionId, out var resource):
                        name = resource.Name;
                        icon = SimplifiedIcons.Resources;
                        return true;
                    case EntityType.Enemy when EnemyDesc.TryGet((EnemyType)Props.descriptionId, out var enemy):
                        name = enemy.Name;
                        icon = SimplifiedIcons.Creatures;
                        return true;
                    case EntityType.Building when BuildingDesc.TryGet(Props.descriptionId, out var building):
                        name = building.Name;
                        icon = SimplifiedIcons.Buildings;
                        return true;
                    default:
                        name = default;
                        icon = default;
                        return false;
                }
            }
        }

        [RishValueType]
        public struct CompendiumEntityProps
        {
            public EntityType entityType;
            public int descriptionId;
        }

        [RishValueType]
        public struct CompendiumEntityState
        {
            public float opacity;
            public bool showUntrackButton;
        }
    }
}