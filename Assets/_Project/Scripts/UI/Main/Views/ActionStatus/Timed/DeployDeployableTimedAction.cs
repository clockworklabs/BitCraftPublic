using System;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        // TODO: We can't get the collectible because the player action has no entityId or recipeId
        public partial class DeployableTimedAction : RishElement<DeployDeployableTimedActionProps, DeployDeployableTimedActionState>/*, IPropsListener*/
        {
            public enum Action { Deploy, Store }

            /*void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }*/

            protected override Element Render() => TimedAction.Create(
                name: State.name,
                action: Props.action switch
                {
                    Action.Deploy => "Deploying",
                    Action.Store => "Storing"
                },
                iconSpriteAddress: State.iconSpriteAddress,
                iconSize: IconSize.Square,
                startTimeMs: Props.startTimeMs,
                duration: Props.duration);

            /*private void Setup()
            {
                string name, iconSpriteAddress;

                if (DeployableStateV2.TryGet(Props.targetEntityId, out var deployableState) && DeployableDescV3.TryGet(deployableState.DeployableDescriptionId, out var deployable) && CollectibleDesc.TryGet(deployable.DeployFromCollectibleId, out var collectible))
                {
                    name = collectible.Name;
                    iconSpriteAddress = collectible.IconAssetName;
                }
                else
                {
                    throw new ArgumentOutOfRangeException();
                }
                
                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
            }*/
        }

        [RishValueType]
        public struct DeployDeployableTimedActionProps
        {
            // public ulong targetEntityId;
            public long startTimeMs;
            public float duration;
            public DeployableTimedAction.Action action;
        }

        [RishValueType]
        public struct DeployDeployableTimedActionState
        {
            public RishString name;
            public RishString iconSpriteAddress;
        }
    }
}