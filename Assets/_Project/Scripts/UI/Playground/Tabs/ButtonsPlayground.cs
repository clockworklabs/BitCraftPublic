using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ButtonsTab => new Tab { title = "Buttons", modalContent = ButtonsPlayground.Create() };

        public partial class ButtonsPlayground : RishElement
        {
            protected override Element Render() => VStack.Create(
                className: "align-items-center",
                gap: 4,
                children: new Children {
                    LargeButton.Create(action: OnAction, label: "Test Large Button"),
                    LargeButton.Create(action: OnAction, label: "Button", icon: BasicIcons.ArrowDown, disabled: true),
                    LargeButton.Create(action: OnAction, label: "Large Button", type: LargeButton.Type.Secondary),
                    SmallButton.Create(action: OnAction, label: "Small Button"),
                    SmallButton.Create(action: OnAction, label: "Irreversible Button", irreversible: true),
                    SmallButton.Create(action: OnAction, label: "Irreversible Button", irreversible: true, type: SmallButton.Type.Secondary),
                    SmallButton.Create(action: OnAction, icon: BasicIcons.Cross),
                    SmallButton.Create(action: OnAction, label: "Overlay Button", context: UIContext.HUD),
                    LeftLargeButton.Create(action: OnAction, label: "Test Left Large Button")
                });

            private void OnAction() => UnityEngine.Debug.Log("Action!");
        }
    }
}