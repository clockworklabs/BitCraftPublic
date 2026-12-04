using RishUI;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground : IApp
    {
        private const string LoremIpsum = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur. Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum.";

        Element IApp.GetRoot(bool recovered) => Root.Create();

        private partial class Root : RishElement, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                PlaygroundSession.Connect();
            }

            void IMountingListener.ElementWillUnmount()
            {
                PlaygroundSession.Disconnect();
            }

            protected override Element Render()
            {
                var tabs = new Tab[]
                {
                    TypographyTab,
                    IconsTab,
                    ColorsTab,
                    LabelsTab,
                    ButtonsTab,
                    TooltipsTab,
                    SliderTab,
                    ModalTab,
                    EntitiesTab,
                    TilesTab,
                    ProgressBarTab,
                    SiegeBarTab,
                    InputTab,
                    ToggleTab,
                    ContainersTab,
                    ChecklistTab,
                    TabsTab,
                    ScrollViewTab,
                    DragAreaTab,
                    ExpandableViewsTab,
                    BuffsAndDebuffsTab,
                    TablesTab,
                    PaginatedTablesTab,
                };

                return AppContent.Create(content: Body.Create(children: TabController.Create(tabs: tabs)));
            }
        }
    }
}