using RishUI;
using RishUI.Events;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class BuildingHUD : RishElement<BuildingPanelProps, BuildingPanelState>, IMountingListener, IPropsListener
    {
        public enum SortType { Alphabetical, Tier }
        public enum Filter { NoFilter, Unacquired }

        public enum Tabs
        {
            All,
            Crafting,
            Rest,
            Storage,
            Decor,
            Interiors,
            Empire,
            Paving,
            PillarShaping,
            Planting,
            Claim,
            Count
        }

        public BuildingHUD()
        {
            RegisterCallback<PointerDownEvent>(OnPointerDown, EventPhase.TrickleDown);
        }

        void IMountingListener.ElementDidMount()
        {
            ConstructionController.OnToggleChaining += UpdateChaining;
        }

        void IMountingListener.ElementWillUnmount()
        {
            ConstructionController.OnToggleChaining -= UpdateChaining;
            ConstructionController.DisableChaining();
        }

        void IPropsListener.PropsDidChange()
        {
            if (State.tab != Tabs.Count)
            {
                return;
            }

            SetTab(Props.tabs);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => SelectorContext.Create(
            className: "absolute-fill",
            children: new Children
            {
                TopPanel.Create(
                    tab: State.tab,
                    buildMode: Props.buildMode,
                    chaining: State.chaining,
                    onNavigation: SetTab),
                Bottom.Create(
                    tab: State.tab,
                    buildMode: Props.buildMode,
                    chaining: State.chaining)
            });

        private static void OnPointerDown(PointerDownEvent evt)
        {
            // clicking anywhere in the menu should stop construction mode
            ConstructionController.CancelConstruction();
            PlayerActionController.Shared.StopPaving();
            PlayerActionController.Shared.StopPillarShaping();
        }

        private void UpdateChaining() => SetChaining(ConstructionController.Chaining);

        public static bool IsConstructionTab(int index) => index <= 6;
        public static bool IsConstructionTab(Tabs constructionTab) => IsConstructionTab((int)constructionTab);

        public static string GetTabName(int index) => GetTabName((Tabs)index);
        public static string GetTabName(Tabs constructionTab) => constructionTab switch
        {
            Tabs.All => "All",
            Tabs.Crafting => "Crafting",
            Tabs.Rest => "Rest",
            Tabs.Storage => "Storage",
            Tabs.Decor => "Decor",
            Tabs.Interiors => "Interiors",
            Tabs.Paving => "Paving",
            Tabs.PillarShaping => "Pillar Shaping",
            Tabs.Claim => "Claim",
            Tabs.Planting => "Planting",
            Tabs.Empire => "Empire"
        };
    }

    [RishValueType]
    public struct BuildingPanelProps
    {
        public BuildModeCode buildMode;
        public BuildingHUD.Tabs tabs;
    }

    [RishValueType]
    public struct BuildingPanelState
    {
        public BuildingHUD.Tabs tab;
        public bool chaining;

        [Default]
        private static BuildingPanelState Default => new()
        {
            tab = BuildingHUD.Tabs.Count,
            chaining = ConstructionController.Chaining
        };
    }
}