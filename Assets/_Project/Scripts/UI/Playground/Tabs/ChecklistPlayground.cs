using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ChecklistTab => new Tab
        {
            title = "Checklist",
            modalContent = ChecklistPlayground.Create(),
            hudContent = ChecklistPlayground.Create(context: UIContext.HUD)
        };

        public partial class ChecklistPlayground : RishElement<ChecklistPlaygroundProps, ChecklistPlaygroundState>
        {
            protected override Element Render() => VStack.Create(gap: 4, children: new Children
            {
                Checklist.Create(context: Props.context, entries: new RishList<ChecklistEntry>
                {
                    new ChecklistEntry(State.v0, "Entry 1"),
                    new ChecklistEntry(State.v1, "Entry 2"),
                    new ChecklistEntry(State.v2, "Entry 3"),
                    new ChecklistEntry(State.v3, "Entry 4"),
                    new ChecklistEntry(State.v4, "Entry 5")
                }),
                Checklist.Create(context: Props.context, reversed: true, entries: new RishList<ChecklistEntry>
                {
                    new ChecklistEntry(State.v5, "Entry 1"),
                    new ChecklistEntry(State.v6, "Entry 2"),
                    new ChecklistEntry(State.v7, "Entry 3"),
                    new ChecklistEntry(State.v8, "Entry 4"),
                    new ChecklistEntry(State.v9, "Entry 5")
                }),
            });
        }

        [RishValueType]
        public struct ChecklistPlaygroundProps
        {
            public UIContext context;
        }

        [RishValueType]
        public struct ChecklistPlaygroundState
        {
            public bool v0;
            public bool v1;
            public bool v2;
            public bool v3;
            public bool v4;
            public bool v5;
            public bool v6;
            public bool v7;
            public bool v8;
            public bool v9;

            [Default]
            private static ChecklistPlaygroundState Default => new()
            {
                v0 = Random.value < 0.5f,
                v1 = Random.value < 0.5f,
                v2 = Random.value < 0.5f,
                v3 = Random.value < 0.5f,
                v4 = Random.value < 0.5f,
                v5 = Random.value < 0.5f,
                v6 = Random.value < 0.5f,
                v7 = Random.value < 0.5f,
                v8 = Random.value < 0.5f,
                v9 = Random.value < 0.5f
            };
        }
    }
}