using System;
using RishUI;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class BuildingHUD
    {
        public partial class TopPanel : RishElement<TopPanelProps, TopPanelState>, IMountingListener
        {

            void IMountingListener.ElementDidMount()
            {
                ConstructionController.OnConstruction += SetSelectedRecipeId;
            }

            void IMountingListener.ElementWillUnmount()
            {
                ConstructionController.OnConstruction -= SetSelectedRecipeId;
            }

            protected override Element Render()
            {
                var tabsScreens = new Children();
                for (int i = 0, n = (int)Tabs.Count; i < n; i++)
                {
                    var tab = (Tabs)i;
                    var screen = tab switch
                    {
                        Tabs.All => BuildingAllTab.Create(filtering: State.filtering),
                        Tabs.Crafting => BuildingCraftingTab.Create(filtering: State.filtering),
                        Tabs.Rest => BuildingRestTab.Create(filtering: State.filtering),
                        Tabs.Storage => BuildingStorageTab.Create(filtering: State.filtering),
                        Tabs.Empire => BuildingEmpireTab.Create(filtering: State.filtering),
                        Tabs.Decor => BuildingDecorTab.Create(filtering: State.filtering),
                        Tabs.Interiors => BuildingInteriorsTab.Create(filtering: State.filtering),
                        Tabs.Paving => BuildingPavingTab.Create(filtering: State.filtering),
                        Tabs.PillarShaping => BuildingPillarShapingTab.Create(filtering: State.filtering),
                        Tabs.Claim => BuildingClaimTab.Create(),
                        Tabs.Planting => BuildingPlantingTab.Create(filtering: State.filtering)
                    };

                    tabsScreens.Add(BuildingAbstractTab.Create(index: i, content: screen));
                }

                return Props.buildMode == BuildModeCode.Construction
                    ? MotionDiv.Create(
                        key: 1,
                        className: new ClassName
                        {
                            "position-absolute",
                            "top-0",
                            "w-100",
                            "mt-n3",
                            "pointer-detection"
                        },
                        initial: new Initial
                        {
                            translate = new Translate(0, Length.Percent(-100))
                        },
                        animate: new Target
                        {
                            translate = new Translate(0, 0)
                        },
                        exit: new Target
                        {
                            translate = new Translate(0, Length.Percent(-100))
                        },
                        children: ComplexContainer.Create(
                            context: UIContext.HUD,
                            borderDetails: 4,
                            content: MotionDiv.Create(
                                initial: new Initial
                                {
                                    minHeight = false
                                },
                                animate: new Target
                                {
                                    minHeight = Props.tab == Tabs.Crafting ? 488 : 352
                                },
                                children: VStack.Create(
                                    className: "p-5",
                                    gap: 2,
                                    children: new Children
                                    {
                                        SearchAndFilter.Create(
                                            tab: Props.tab,
                                            filtering: State.filtering,
                                            onFiltering: SetFiltering),
                                        TabNavigator.Create(
                                            index: (int)Props.tab,
                                            screens: tabsScreens,
                                            onNavigation: OnNavigation)
                                    }))))
                    : Element.Null;
            }

            private void OnNavigation(int index) => Props.onNavigation?.Invoke((Tabs)index);
        }

        [RishValueType]
        public struct TopPanelProps
        {
            public Tabs tab;
            public BuildModeCode buildMode;
            public bool chaining;

            [IgnoreComparison]
            public Action<Tabs> onNavigation;
        }

        [RishValueType]
        public struct TopPanelState
        {
            public BuildingFiltering filtering;
            public int selectedRecipeId;

            [Default]
            private static TopPanelState Default => new()
            {
                filtering = new BuildingFiltering
                {
                    tierFilter = -1,
                    sort = SortType.Tier
                },
                selectedRecipeId = -1
            };
        }
    }

    [RishValueType]
    public struct BuildingFiltering
    {
        public RishString nameFilter;
        public int tierFilter;
        public BuildingHUD.SortType sort;
        public BuildingHUD.Filter filter;
    }
}