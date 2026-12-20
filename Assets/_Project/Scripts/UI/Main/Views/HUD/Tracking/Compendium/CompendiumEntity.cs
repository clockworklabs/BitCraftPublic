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
                CompendiumTrackedTargets.Subscribe();
                CompendiumTrackedTargets.OnTargetChanged.Add(Sappy.OnTargetChanged);
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
                CompendiumTrackedTargets.OnTargetChanged.Remove(Sappy.OnTargetChanged);
                CompendiumTrackedTargets.Unsubscribe();
            }

            void IPropsListener.PropsDidChange()
            {
                SetOpacity(UserPrefs.TrackingBackgroundOpacity);
                SetupTrackedLocation();
            }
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
                                        TrackingMarkerIcon.Create(symbol: icon),
                                        H6.Create(text: name)
                                    }),
                                HStack.Create(
                                    className: State.showUntrackButton ? string.Empty : "hidden",
                                    gap: 1,
                                    children: new Children
                                    {
                                        SmallButton.Create(
                                            context: UIContext.HUD,
                                            icon: BasicIcons.Pin,
                                            disabled: !State.trackedLocation.HasValue,
                                            action: Sappy.OnPinButtonClicked),
                                        SmallButton.Create(
                                            context: UIContext.HUD,
                                            icon: BasicIcons.Minus,
                                            action: Sappy.OnUntrackButtonClicked)
                                    })
                            })
                    });
            }

            private void OnHoverStart(HoverStartEvent evt) => SetShowUntrackButton(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetShowUntrackButton(false);

            [SapTarget]
            private void OnPinButtonClicked()
            {
                if (!State.trackedLocation.HasValue) return;

                CameraController.Instance.GoToMap(State.trackedLocation.Value);
            }

            [SapTarget]
            private void OnTargetChanged(CompendiumTrackingState.CompendiumTrackedEntity entity)
            {
                if (entity.EntityType != Props.entityType || entity.DescriptionId != Props.descriptionId) return;

                SetupTrackedLocation();
            }

            private void SetupTrackedLocation() => SetTrackedLocation(
                CompendiumTrackedTargets.TryGet(Props.entityType, Props.descriptionId, out var target)
                    ? target.HexTile
                    : (SmallHexTile?)null);

            [SapTarget]
            private void OnUntrackButtonClicked() => CompendiumTrackingState.Clear(Props.entityType, Props.descriptionId);

            private bool TryGetDetails(out RishString name, out string icon)
            {
                switch (Props.entityType)
                {
                    case EntityType.Resource when ResourceDesc.TryGet(Props.descriptionId, out var resource):
                        name = resource.Name;
                        icon = BasicIcons.DiamondTracking;
                        return true;
                    case EntityType.Enemy when EnemyDesc.TryGet((EnemyType)Props.descriptionId, out var enemy):
                        name = enemy.Name;
                        icon = BasicIcons.Claw;
                        return true;
                    case EntityType.Building when BuildingDesc.TryGet(Props.descriptionId, out var building):
                        name = building.Name;
                        icon = BasicIcons.Castle;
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
            public SmallHexTile? trackedLocation;
        }
    }
}