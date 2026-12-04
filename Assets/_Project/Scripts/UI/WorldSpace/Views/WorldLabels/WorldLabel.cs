using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WorldLabel : RishElement<WorldSpaceTooltipProps, WorldSpaceTooltipState>, IMountingListener, IPropsListener<WorldSpaceTooltipProps>
    {
        public enum Color { White, Paper }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate += Sappy.MobileEntityState_OnUpdate;
            SpacetimeService.conn.Db.LocationState.OnUpdate += Sappy.LocationState_OnUpdate;
            UserPrefs.NameTagsMaxDistance.ValueChanged += SappyState.SetMaxDistance;
            UserPrefs.NameTagsDepth.ValueChanged += SappyState.SetDepthPower;
            UserPrefs.ShowLabelsOnHover.ValueChanged += SappyState.SetShowOnHover;
            MouseHover.OnEntityHovered.Add(Sappy.OnEntityHovered);
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= Sappy.MobileEntityState_OnUpdate;
            SpacetimeService.conn.Db.LocationState.OnUpdate -= Sappy.LocationState_OnUpdate;
            UserPrefs.NameTagsMaxDistance.ValueChanged -= SappyState.SetMaxDistance;
            UserPrefs.NameTagsDepth.ValueChanged -= SappyState.SetDepthPower;
            UserPrefs.ShowLabelsOnHover.ValueChanged -= SappyState.SetShowOnHover;
            MouseHover.OnEntityHovered.Remove(Sappy.OnEntityHovered);
        }

        void IPropsListener<WorldSpaceTooltipProps>.PropsDidChange(WorldSpaceTooltipProps? prev)
        {
            if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

            if (MobileEntityState.TryGet(Props.entityId, out var mobileEntityState))
            {
                Setup(mobileEntityState);
            } else if (LocationState.TryGet(Props.entityId, out var locationState))
            {
                Setup(locationState);
            }
            else
            {
                SetHexTile(null);
            }
        }
        void IPropsListener<WorldSpaceTooltipProps>.PropsWillChange() { }

        protected override Element Render() => (Props.show || (State.hovered && State.showOnHover)) && State.hexTile.HasValue
            ? WorldSpaceElement.Create(
                hexTile: State.hexTile,
                offset: Vector3.up * (Props.yOffset ?? 7),
                depthDistance: State.maxDistance,
                depthPower: State.depthPower * State.depthPower * State.depthPower,
                inScreen: new AnchoredElement
                {
                    anchor = Anchor.Bottom,
                    element = Content.Create(
                        color: Props.color,
                        content: Props.content,
                        collapsedContent: Props.collapsedContent)
                })
            : Element.Null;

        [SapTarget(typeof(RemoteTableHandle<EventContext, MobileEntityState>.UpdateEventHandler))]
        private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState oldRow, MobileEntityState newRow)
        {
            if (newRow.EntityId != Props.entityId) return;

            Setup(newRow);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, LocationState>.UpdateEventHandler))]
        private void LocationState_OnUpdate(EventContext context, LocationState oldRow, LocationState newRow)
        {
            if (newRow.EntityId != Props.entityId) return;

            Setup(newRow);
        }
        
        [SapTarget]
        private void OnEntityHovered(ulong entityId) => SetHovered(entityId == Props.entityId);

        private void Setup(MobileEntityState state) => SetHexTile(state.Location.ParentSmallTile);
        private void Setup(LocationState state) => SetHexTile(state.SmallHexTileCoordinates);
    }

    [RishValueType]
    public struct WorldLabelContent
    {
        public SmallBadgeProps badge;
        public RishString icon;
        public RishString spriteAddress;
        public RishString title;
        public RishString detail1;
        public RishString detail2;
        public bool grow;
        public bool green;
        public bool greenDetail1;
        public bool greenDetail2;
    }

    [RishValueType]
    public struct WorldSpaceTooltipProps
    {
        public ulong entityId;
        public bool show;
        public float? yOffset;
        public WorldLabel.Color color;
        public RishList<WorldLabelContent> collapsedContent;
        public RishList<WorldLabelContent> content;
    }

    [RishValueType]
    public struct WorldSpaceTooltipState
    {
        public SmallHexTile? hexTile;
        public int maxDistance;
        public int depthPower;
        public bool hovered;
        public bool showOnHover;

        [Default]
        private static WorldSpaceTooltipState Default => new()
        {
            maxDistance = UserPrefs.NameTagsMaxDistance,
            depthPower = UserPrefs.NameTagsDepth,
            showOnHover = UserPrefs.ShowLabelsOnHover,
        };
    }
}