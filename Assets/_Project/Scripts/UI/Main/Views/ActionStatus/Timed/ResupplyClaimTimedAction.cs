using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class ResupplyClaimTimedAction : RishElement<ResupplyClaimTimedActionProps, ResupplyClaimTimedActionState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TimedAction.Create(
                name: State.name,
                action: "Resupplying",
                iconSpriteAddress: State.iconSpriteAddress,
                iconSize: IconSize.Square,
                startTimeMs: Props.startTimeMs,
                duration: Props.duration,
                targetEntityId: Props.targetEntityId);

            private void Setup()
            {
                string name, iconSpriteAddress;
                Tier tier;
                if (BuildingState.TryGet(Props.targetEntityId, out var buildingState) &&
                    BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var building))
                {
                    name = building.Name;
                    iconSpriteAddress = building.IconAssetName;
                    tier = building.Level;
                }
                else
                {
                    throw new ArgumentException("Building not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
            }
        }

        [RishValueType]
        public struct ResupplyClaimTimedActionProps
        {
            public ulong targetEntityId;
            public long startTimeMs;
            public float duration;
        }

        [RishValueType]
        public struct ResupplyClaimTimedActionState
        {
            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
        }
    }
}