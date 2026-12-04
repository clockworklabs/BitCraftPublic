using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class PlaceableInteractProgressiveAction : RishElement<PlaceableInteractProgressiveActionProps, PlaceableInteractProgressiveActionState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate += HealthState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate -= HealthState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => ProgressiveAction.Create(
                iconSpriteAddress: State.iconSpriteAddress,
                iconSize: IconSize.Square,
                tier: State.tier,
                name: State.name,
                action: State.action,
                progress: State.progress,
                total: State.total,
                toolType: State.toolType,
                skillId: State.skillId,
                duration: Props.duration,
                estimatedTimeLeft: State.estimatedTimeLeft,
                targetEntityId: Props.targetEntityId);

            private void HealthState_OnUpdate(EventContext ctx, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Props.targetEntityId) return;

                Setup();
            }

            private void Setup()
            {
                string name, iconSpriteAddress;
                int toolType, total;
                int skillId;
                Tier tier;
                if (PlaceableInteractionDesc.TryGet(Props.recipeId, out var interaction))
                {
                    toolType = interaction.ToolRequirements.FirstOrDefault()?.ToolType ?? 0;
                    skillId = interaction.LevelRequirements.FirstOrDefault()?.SkillId ?? 0;

                    var placeableDesc = PlaceableState.TryGet(Props.targetEntityId, out var placeable) &&
                                         placeable.PlaceableId == interaction.PlaceableId
                        ? SpacetimeService.conn.Db.PlaceableDesc.Id.Find(placeable.PlaceableId)
                        : null;
                    if (placeableDesc != null)
                    {
                        name = placeableDesc.Name;
                        iconSpriteAddress = placeableDesc.IconAssetName;
                        tier = placeableDesc.Tier;
                        total = placeableDesc.MaxHealth;
                        SetAction(interaction.VerbPhrase);
                    }
                    else
                    {
                        throw new UnityException("Placeable not found");
                    }
                }
                else
                {
                    throw new UnityException("Placeable Interaction not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetToolType(toolType);
                SetSkillId(skillId);
                SetTotal(total);

                Setup(HealthState.Get(Props.targetEntityId));
            }

            private void Setup(HealthState state)
            {
                SetProgress(state != null ? Mathf.CeilToInt(state.Health) : 0);
                if (PlaceableInteractionDesc.TryGet(Props.recipeId, out var interaction))
                {
                    var estimatedTimeLeft = ProgressiveActionState.EstimatedTime(interaction, State.progress);
                    SetEstimatedTimeLeft(estimatedTimeLeft);
                }
            }
        }

        [RishValueType]
        public struct PlaceableInteractProgressiveActionProps
        {
            public ulong targetEntityId;
            public int recipeId;
            public float duration;
        }

        [RishValueType]
        public struct PlaceableInteractProgressiveActionState
        {
            public int progress;
            public int total;
            public float estimatedTimeLeft;
            public RishString action;
            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
            public int skillId;
        }
    }
}