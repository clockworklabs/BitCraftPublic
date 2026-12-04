using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class CharacterEquipmentTab
    {
        public partial class PresetPreview : RishElement<CharacterPresetProps, CharacterPresetState>, IPropsListener<CharacterPresetProps>
        {
            private const float RTLDelay = 0f;
            private const float SilhouetteDelay = 0.1f;
            private const float PocketsDelay = 0.2f;

            private static readonly Spring PositionSpring = new(Spring.Soft)
            {
                damping = 40,
                inverseMass = 1 / 3f
            };
            private static readonly TransitionDetails RTLPositionSpring = new(PositionSpring)
            {
                delay = RTLDelay,
            };
            private static readonly TransitionDetails SilhouettePositionSpring = new(PositionSpring)
            {
                delay = SilhouetteDelay,
            };
            private static readonly TransitionDetails PocketsPositionSpring = new(PositionSpring)
            {
                delay = PocketsDelay,
            };

            private static readonly Tween OpacityTween = new()
            {
                ease = Ease.Back,
                duration = 0.2f
            };
            private static readonly TransitionDetails RTLOpacityTween = new(OpacityTween)
            {
                delay = RTLDelay,
            };
            private static readonly TransitionDetails SilhouetteOpacityTween = new(OpacityTween)
            {
                delay = SilhouetteDelay,
            };
            private static readonly TransitionDetails PocketsOpacityTween = new(OpacityTween)
            {
                delay = PocketsDelay,
            };

            void IPropsListener<CharacterPresetProps>.PropsDidChange(CharacterPresetProps? prev)
            {
                SetEquippedScale(0);
                if (Props.isEquipped && prev.HasValue && !prev.Value.isEquipped)
                {
                    DoMotion.Spring(Sappy.GetEquippedScale, SappyState.SetEquippedScale, 1);
                }
            }
            void IPropsListener<CharacterPresetProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var left = Length.Percent((Props.index - Props.inspectedIndex) * 100);
                var right = Length.Percent((Props.inspectedIndex - Props.index) * 100);
                var opacity = Props.isVisible ? 1 : 0;

                return Div.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        Props.isVisible ? null : "pointer-none"
                    },
                    children: new Children
                    {
                        MotionDiv.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "justify-content-center",
                                "align-items-center"
                            },
                            initial: new Initial
                            {
                                left = false,
                                right = false,
                                opacity = false
                            },
                            animate: new Target
                            {
                                left = left,
                                right = right,
                                opacity = opacity,
                                transition = new Transition
                                {
                                    left = RTLPositionSpring,
                                    right = RTLPositionSpring,
                                    opacity = RTLOpacityTween,
                                }
                            },
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "equipment-rtls",
                                    "themed",
                                    "tint-wine--10"
                                },
                                style: new Style
                                {
                                    scale = 1 - Mathf.Sin(State.equippedScale * Mathf.PI) * 0.2f
                                },
                                spriteAddress: "UI/Character/character-equipment-rtls")),
                        MotionDiv.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "justify-content-center",
                                "align-items-center"
                            },
                            initial: new Initial
                            {
                                left = false,
                                right = false,
                                opacity = false
                            },
                            animate: new Target
                            {
                                left = left,
                                right = right,
                                opacity = opacity,
                                transition = new Transition
                                {
                                    left = SilhouettePositionSpring,
                                    right = SilhouettePositionSpring,
                                    opacity = SilhouetteOpacityTween,
                                }
                            },
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "equipment-silhouette",
                                    "themed",
                                    "tint-paper"
                                },
                                spriteAddress: "UI/character-equipment-silhouette-fill",
                                children: Image.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "themed",
                                        "tint-wine--05"
                                    },
                                    spriteAddress: "UI/character-equipment-silhouette-fill",
                                    children: Image.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            "themed",
                                            "tint-wine--10"
                                        },
                                        spriteAddress: "UI/character-equipment-silhouette-stroke")))),
                        MotionDiv.Create(
                            className: "absolute-fill",
                            initial: new Initial
                            {
                                left = false,
                                right = false,
                                opacity = false
                            },
                            animate: new Target
                            {
                                left = left,
                                right = right,
                                opacity = opacity,
                                transition = new Transition
                                {
                                    left = PocketsPositionSpring,
                                    right = PocketsPositionSpring,
                                    opacity = PocketsOpacityTween,
                                }
                            },
                            children: VStack.Create(
                                className: "align-items-center",
                                // Keep row spacing separate from the pocket containers' margins.
                                separator: Div.Create(className: new ClassName { "spacer-7", "pointer-none" }),
                                children: new Children
                                {
                                    EquipmentPocket.Create(key: 1, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.HeadClothing),
                                    EquipmentPocket.Create(key: 2, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.TorsoClothing),
                                    HStack.Create(
                                        className: new ClassName
                                        {
                                            "align-self-stretch",
                                            "justify-content-between",
                                        },
                                        children: new Children
                                        {
                                            EquipmentPocket.Create(key: 1, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.HandClothing),
                                            EquipmentPocket.Create(key: 2, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.BeltClothing),
                                            EquipmentPocket.Create(key: 3, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.FeetArtifact),
                                            EquipmentPocket.Create(key: 4, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.HandArtifact)
                                        }),
                                    EquipmentPocket.Create(key: 3, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.LegClothing),
                                    EquipmentPocket.Create(key: 4, entityId: Props.entityId, presetIndex: Props.index, slot: EquipmentSlotType.FeetClothing)
                                }))
                    });
            }

            [SapTarget]
            private float GetEquippedScale() => State.equippedScale;
        }

        [RishValueType]
        public struct CharacterPresetProps
        {
            public ulong entityId;
            public int index;
            public int inspectedIndex;
            public bool isEquipped;

            public bool isVisible => index == inspectedIndex;
        }

        [RishValueType]
        public struct CharacterPresetState
        {
            public float equippedScale;
        }
    }
}
