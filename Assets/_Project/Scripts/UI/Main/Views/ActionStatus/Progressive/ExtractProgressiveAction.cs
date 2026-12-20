using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class ExtractProgressiveAction : RishElement<ExtractProgressiveActionProps, ExtractProgressiveActionState>, IMountingListener, IPropsListener<ExtractProgressiveActionProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ResourceHealthState.OnUpdate += OnResourceHealthUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ResourceHealthState.OnUpdate -= OnResourceHealthUpdate;
            }

            void IPropsListener<ExtractProgressiveActionProps>.PropsDidChange(ExtractProgressiveActionProps? prev)
            {
                if (prev.HasValue && prev.Value.targetEntityId == Props.targetEntityId && prev.Value.recipeId == Props.recipeId) return;

                Setup();
            }
            void IPropsListener<ExtractProgressiveActionProps>.PropsWillChange() { }

            protected override Element Render() => ProgressiveAction.Create(
                iconSpriteAddress: State.iconSpriteAddress,
                iconSize: IconSize.Square,
                tier: State.tier,
                name: State.name,
                action: State.verb,
                progress: State.progress,
                estimatedTimeLeft: State.estimatedTimeLeft,
                total: State.total,
                toolType: State.toolType,
                skillId: State.skillId,
                duration: Props.duration,
                targetEntityId: Props.targetEntityId,
                hideProgressBarLabel: State.ignoreDamage);

            private void Setup()
            {
                string name, iconSpriteAddress, verb;
                int toolType, total;
                int skillId;
                Tier tier;
                bool ignoreDamage;
                if (ExtractionRecipeDesc.TryGet(Props.recipeId, out var extractionRecipe))
                {
                    toolType = extractionRecipe.ToolRequirements.FirstOrDefault()?.ToolType ?? 0;
                    skillId = extractionRecipe.LevelRequirements.FirstOrDefault()?.SkillId ?? 0;
                    verb = extractionRecipe.VerbPhrase;

                    if (ResourceDesc.TryGet(extractionRecipe.ResourceId, out var resource))
                    {
                        name = resource.Name;
                        iconSpriteAddress = resource.IconAssetName;
                        tier = resource.Tier;
                        total = resource.MaxHealth;
                        ignoreDamage = resource.IgnoreDamage;
                    }
                    else
                    {
                        throw new UnityException("Resource not found");
                    }
                }
                else
                {
                    throw new UnityException("Extraction Recipe not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetToolType(toolType);
                SetSkillId(skillId);
                SetTotal(total);
                SetVerb(verb);
                SetIgnoreDamage(ignoreDamage);

                Setup(ResourceHealthState.Get(Props.targetEntityId));
            }

            private void OnResourceHealthUpdate(EventContext ctx, ResourceHealthState oldValue, ResourceHealthState newValue)
            {
                if (newValue.EntityId != Props.targetEntityId) return;

                Setup(newValue);
            }

            private void Setup(ResourceHealthState state)
            {
                SetProgress(state?.Health ?? 0);
                if (ExtractionRecipeDesc.TryGet(Props.recipeId, out var extractionRecipe))
                {
                    var estimatedTimeLeft = ProgressiveActionState.EstimatedTime(extractionRecipe, State.progress);
                    SetEstimatedTimeLeft(estimatedTimeLeft);
                }
            }

        }

        [RishValueType]
        public struct ExtractProgressiveActionProps
        {
            public ulong targetEntityId;
            public int recipeId;
            public float duration;
        }

        [RishValueType]
        public struct ExtractProgressiveActionState
        {
            public int progress;
            public int total;

            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
            public int skillId;
            public float estimatedTimeLeft;
            public RishString verb;
            public bool ignoreDamage;
        }
    }
}