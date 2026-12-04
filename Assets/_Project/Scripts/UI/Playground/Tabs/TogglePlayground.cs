using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ToggleTab => new Tab
        {
            title = "Toggle",
            modalContent = TogglePlayground.Create()
        };

        public partial class TogglePlayground : RishElement<NoProps, TogglePlaygroundState>
        {
            protected override Element Render() => VStack.Create(
                className: "align-items-center",
                gap: 1,
                children: new Children
                {
                    Toggle.Create(
                        on: State.on,
                        action: SetOn),
                    Toggle.Create(
                        on: State.on,
                        disabled: true,
                        action: SetOn)
                });
        }

        [RishValueType]
        public struct TogglePlaygroundState
        {
            public bool on;
        }
    }
}