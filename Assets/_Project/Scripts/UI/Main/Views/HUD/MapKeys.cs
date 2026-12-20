using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class MapKeys : RishElement<NoProps, MapKeysState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                MapCursor.Move += MapCursorMove;
                MapCursorMove(Vector2.zero);
            }

            void IMountingListener.ElementWillUnmount()
            {
                MapCursor.Move -= MapCursorMove;
            }

            protected override Element Render()
            {
                var regionName = State.regionName.IsEmpty ? $"Region {{0}}|~{State.regionIndex}" : State.regionName.ToString();

                return MotionDiv.Create(
                    key: 2,
                    className: new ClassName
                    {
                        "position-absolute",
                        "bottom-0",
                        "mb-3",
                        "left-50",
                        "translate-x"
                    },
                    initial: new Initial { opacity = 0 },
                    animate: new Target { opacity = 1 },
                    exit: new Target { opacity = 0 },
                    children: SimpleContainer.Create(
                        className: "p-3",
                        context: UIContext.HUD,
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "themed",
                                "text-azure"
                            },
                            gap: 3,
                            children: new Children
                            {
                                H6.Create(className: "map-coordinates", text: $"{{0}} (R{{1}}) | {{2}}|~{regionName}|~{State.regionIndex}|~{State.teleportCoordinates}"),
                                BadgeLabel.Create(badge: BasicIcons.LeftClick, label: "Set destination", bold: true),
                                BadgeLabel.Create(badge: BasicIcons.ScrollWheel, label: "Zoom", bold: true),
                                BadgeLabel.Create(badge: BasicIcons.WASD, label: "Pan", bold: true),
                                HStack.Create(
                                    gap: 1,
                                    className: "align-items-center",
                                    children: new Children
                                    {
                                        KeyBadge.Create(keyCode: KeyCode.F2),
                                        H6.Create(text: $"Toggle Empire Grid"),
                                    }),
#if !BITCRAFT_PRODUCTION
                                CheatModes.IsGameMaster
                                    ? HStack.Create(
                                        gap: 1,
                                        className: "align-items-center",
                                        children: new Children
                                        {
                                            KeyBadge.Create(keyCode: KeyCode.LeftControl),
                                            H6.Create(text: "+"),
                                            KeyBadge.Create(keyCode: KeyCode.T),
                                            H6.Create(text: $"Teleport to {{0}}|~{State.teleportCoordinates}")
                                        })
                                    : Element.Null
#endif
                            })));
            }

            private void MapCursorMove(Vector2 position)
            {
                var floatHexTile = PlayerActionController.Shared.GetFloatHexTileOnMapMouseHover();
                if (!floatHexTile.HasValue)
                {
                    SetTeleportCoordinates(default);
                    SetRegionIndex(default);
                    SetRegionName(default);
                    return;
                }

                var hoveredTile = floatHexTile.Value;
                var offsetCoordinates = hoveredTile.ParentLargeTile.ToOffsetCoordinates();
                SetTeleportCoordinates(new Vector2Int(offsetCoordinates.Z, offsetCoordinates.X));

                var regionIndex = hoveredTile.ChunkCoordinates.RegionIndex;
                SetRegionIndex(regionIndex);
                SetRegionName(SpacetimeService.global.Db.WorldRegionNameState.Id.Find(regionIndex)?.PlayerFacingName);
            }
        }

        [RishValueType]
        public struct MapKeysState
        {
            public Vector2Int teleportCoordinates;
            public byte regionIndex;
            public RishString regionName;
        }
    }
}
