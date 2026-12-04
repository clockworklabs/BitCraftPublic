using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class PlaceablePlaceTimedAction : RishElement<PlaceablePlaceTimedActionProps, PlaceablePlaceTimedActionState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.isValid
                ? TimedAction.Create(
                    name: State.name,
                    action: "Placing",
                    iconSpriteAddress: State.iconSpriteAddress,
                    iconSize: IconSize.Square,
                    tier: State.tier,
                    startTimeMs: Props.startTimeMs,
                    duration: Props.duration,
                    toolType: State.toolType,
                    skillId: State.skillId)
                : Element.Null;

            private void Setup()
            {
                var recipe = SpacetimeService.conn.Db.PlaceablePlacementDesc.Id.Find(Props.recipeId);
                var placeable = recipe != null
                    ? SpacetimeService.conn.Db.PlaceableDesc.Id.Find(recipe.PlacedPlaceableId)
                    : null;

                if (recipe == null || placeable == null)
                {
                    SetIsValid(false);
                    SetName(null);
                    SetIconSpriteAddress(null);
                    SetTier(default);
                    SetToolType(0);
                    SetSkillId(0);
                    return;
                }

                SetIsValid(true);
                SetName(placeable.Name);
                SetIconSpriteAddress(placeable.IconAssetName);
                SetTier(placeable.Tier);
                SetToolType(recipe.ToolRequirements.FirstOrDefault()?.ToolType ?? 0);
                SetSkillId(recipe.LevelRequirements.FirstOrDefault()?.SkillId ?? 0);
            }
        }

        [RishValueType]
        public struct PlaceablePlaceTimedActionProps
        {
            public int recipeId;
            public long startTimeMs;
            public float duration;
        }

        [RishValueType]
        public struct PlaceablePlaceTimedActionState
        {
            public bool isValid;
            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int toolType;
            public int skillId;
        }
    }
}