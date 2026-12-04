using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using EmpireOwnerType = BitCraft.Global.EmpireOwnerType;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class EmpireTooltip : RishElement<NoProps, EmpireTooltipState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            MapCursor.HoverStart += MapHoverOnHoverStart;
            MapCursor.HoverEnd += ClearState;
        }

        void IMountingListener.ElementWillUnmount()
        {
            MapCursor.HoverStart -= MapHoverOnHoverStart;
            MapCursor.HoverEnd -= ClearState;
        }

        protected override Element Render() => !State.title.IsEmpty
            ? Div.Create(
                className: new ClassName
                {
                    "map-tooltip",
                    "position-absolute"
                },
                style: new Style
                {
                    left = Length.Percent(State.position.x * 100f),
                    bottom = Length.Percent(State.position.y * 100f),
                },
                children: ComplexContainer.Create(
                    className: new ClassName
                    {
                        "p-4",
                        "themed",
                        "text-azure",
                        "translate-x",
                        "mb-1"
                    },
                    borderDetails: RTLDetails.Simple(),
                    context: UIContext.HUD,
                    content: VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H6.Create(
                                className: "text-center",
                                text: State.title),
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    State.population > 0
                                        ? HStack.Create(
                                            gap: 1,
                                            children: new Children
                                            {
                                                P.Create(text: "Population"),
                                                FlexibleRTL.Create(className: "flex-grow-1"),
                                                P.Create(text: State.population.ToString())
                                            }
                                        )
                                        : Element.Null,
                                    State.territory > 0
                                        ? HStack.Create(
                                            gap: 1,
                                            children: new Children
                                            {
                                                P.Create(text: "Territory"),
                                                FlexibleRTL.Create(className: "flex-grow-1"),
                                                P.Create(text: State.territory.ToString())
                                            }
                                        )
                                        : Element.Null
                                })
                        })))
            : Element.Null;

        private void MapHoverOnHoverStart(Vector2 position)
        {
            if (!UserPrefs.ShowEmpireTerritory)
            {
                ClearState();
                return;
            }

            var floatHexTile = PlayerActionController.Shared.GetFloatHexTileOnMapMouseHover().GetValueOrDefault();
            var empireChunk = SpacetimeService.global.Db.EmpireChunkState.ChunkIndex.Find(TerrainChunkState.CalculateChunkIndex(floatHexTile.ChunkCoordinates));

            if (empireChunk == null || empireChunk.EmpireEntityId == 0)
            {
                ClearState();
                return;
            }

            var empireState = SpacetimeService.global.Db.EmpireState.EntityId.Find(empireChunk.EmpireEntityId);
            if (empireState == null || empireState.OwnerType == EmpireOwnerType.Npc)
            {
                ClearState();
                return;
            }

            SetTitle(empireState.Name);
            SetPopulation(SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(empireChunk.EmpireEntityId).Count());
            SetTerritory(SpacetimeService.global.Db.EmpireChunkState.EmpireEntityId.Filter(empireChunk.EmpireEntityId).Count());
            SetPosition(position);
        }

        private void ClearState()
        {
            SetTitle(default);
            SetPopulation(0);
            SetTerritory(0);
            SetPosition(Vector2.zero);
        }
    }

    [RishValueType]
    public struct EmpireTooltipState
    {
        public RishString title;
        public int population;
        public int territory;
        public Vector2 position;
    }
}