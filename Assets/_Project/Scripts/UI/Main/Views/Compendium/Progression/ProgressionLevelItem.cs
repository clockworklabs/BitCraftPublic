using RishUI;
using RishUI.Events;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionLevelItem : RishElement<ProgressionLevelItemProps, ProgressionLevelItemState>, IMountingListener, IPropsListener
        {
            private ProgressionUnlocksList List { get; set; }

            public ProgressionLevelItem()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
            }

            void IMountingListener.ElementDidMount()
            {
                List = GetFirstAncestorOfType<ProgressionUnlocksList>();
            }
            void IMountingListener.ElementWillUnmount() { }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.children.Count > 0
                ? HStack.Create(
                    className: new ClassName
                    {
                        "p-3",
                        Props.hasBackground
                            ? new ClassName { "themed", "bg-sand--10" }
                            : default,
                    },
                    gap: 3,
                    children: new Children
                    {
                        H6.Create(className: "compendium-progression-lv-column", text: $"{Props.level}"),
                        VStack.Create(
                            gap: 2,
                            children: State.children)
                    })
                : Element.Null;

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    var children = new Children();
                    foreach (var id in Props.equipmentUnlocks)
                    {
                        children.Add(ProgressionUnlockAction.Create(key: (ulong)id, id: id, actionType: ProgressionUnlockAction.ActionType.Equip));
                    }
                    foreach (var id in Props.craftingUnlocks)
                    {
                        children.Add(ProgressionUnlockAction.Create(key: (ulong)id, id: id, actionType: ProgressionUnlockAction.ActionType.Craft));
                    }
                    foreach (var id in Props.extractionUnlocks)
                    {
                        children.Add(ProgressionUnlockAction.Create(key: (ulong)id, id: id, actionType: ProgressionUnlockAction.ActionType.Extract));
                    }
                    foreach (var id in Props.abilityUnlocks)
                    {
                        children.Add(ProgressionUnlockAction.Create(key: (ulong)id, id: id, actionType: ProgressionUnlockAction.ActionType.Ability));
                    }
                    foreach (var id in Props.knowledgeUnlocks)
                    {
                        children.Add(ProgressionUnlockAction.Create(key: (ulong)id, id: id, actionType: ProgressionUnlockAction.ActionType.Knowledge));
                    }
                    SetChildren(children);
                }
            }

            private void OnVisualChange(VisualChangeEvent evt)
            {
                List.SetSize(Props.level, Layout.height);
            }
        }

        [RishValueType]
        public struct ProgressionLevelItemProps
        {
            public int level;
            public bool hasBackground;
            public RishList<int> equipmentUnlocks;
            public RishList<int> craftingUnlocks;
            public RishList<int> extractionUnlocks;
            public RishList<int> abilityUnlocks;
            public RishList<int> knowledgeUnlocks;
        }

        [RishValueType]
        public struct ProgressionLevelItemState
        {
            public Children children;
        }
    }
}