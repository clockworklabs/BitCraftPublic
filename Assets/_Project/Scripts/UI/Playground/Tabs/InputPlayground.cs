using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab InputTab => new Tab
        {
            title = "Input",
            modalContent = InputPlayground.Create(context: UIContext.Modal),
            hudContent = InputPlayground.Create(context: UIContext.HUD)
        };

        public partial class InputPlayground : RishElement<TextInputPlaygroundProps, TextInputPlaygroundState>
        {
            protected override Element Render() => VStack.Create(gap: 2, children: new Children
            {
                TextInput.Create(context: Props.context, value: State.v0, onChange: SetV0),
                TextInput.Create(context: Props.context, value: State.v0, updateOnEveryKeystroke: true, displayValue: "Placeholder", displayValueIsPlaceholder: true, onChange: SetV0),
                TextInput.Create(context: Props.context, value: State.v0, displayValue: "Password", isPassword: true, displayValueIsPlaceholder: true, onChange: SetV0, size: AbstractInputField.Size.Small),
                NumericInput.Create(context: Props.context, value: State.v1, onChange: SetV1, step: 5),
                NumericInput.Create(context: Props.context, value: State.v1, onChange: SetV1, step: 5, range: new Vector2Int(-5, 25), showRange: true, showMax: true),
                NumericInput.Create(context: Props.context, value: State.v1, onChange: SetV1, step: 5, range: new Vector2Int(-5, 25), showSlider: true),
                SubmitTextInput.Create(context: Props.context, value: State.v2, onChange: SetV2, submitAction: Submit),
                Dropdown.Create(
                    index: State.v3,
                    options: new RishList<DropdownOption>
                    {
                        "Option 1",
                        "Option 2",
                        "Option 3",
                        "Option 4",
                        "Option 5",
                        "Option 6",
                        "Option 7",
                        "Option 8",
                        "Option 9",
                        "Option 10",
                        "Option 11",
                        "Option 12",
                        "Option 13",
                        "Option 14",
                        "Option 15",
                        "Option 16",
                        "Option 17",
                        "Option 18",
                        "Option 19",
                        "Option 20",
                    },
                    action: SetV3),
                Dropdown.Create(
                    index: State.v4,
                    placeholder: "Choose",
                    options: new RishList<DropdownOption>
                    {
                        "Option 1",
                        "Option 2",
                        "Option 3",
                        "Option 4",
                        "Option 5",
                        "Option 6",
                        "Option 7",
                        "Option 8",
                        "Option 9",
                        "Option 10",
                        "Option 11",
                        "Option 12",
                        "Option 13",
                        "Option 14",
                        "Option 15",
                        "Option 16",
                        "Option 17",
                        "Option 18",
                        "Option 19",
                        "Option 20",
                    },
                    action: SetV4),
                Dropdown.Create(
                    index: State.v5,
                    placeholder: "Choose",
                    options: new RishList<DropdownOption>
                    {
                        new DropdownOption
                        {
                            icon = BasicIcons.Key2,
                            label = "Option 1",
                            metadata = "Data"
                        },
                        "Option 2",
                        new DropdownOption
                        {
                            label = "Option 3",
                            metadata = "Data"
                        }
                    },
                    action: SetV5),
                TextArea.Create(
                    style: new Style
                    {
                        height = 400
                    },
                    context: Props.context,
                    value: State.v6,
                    maxLength: 140,
                    onChange: SetV6),
                Collapsible.Create(
                    context: Props.context,
                    header: H5.Create(
                        className: Props.context == UIContext.HUD ? "text-white" : string.Empty,
                        text: "Collapsible"),
                    content: VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            H6.Create(
                                className: Props.context == UIContext.HUD ? "text-white" : string.Empty,
                                text: "Content header"),
                            P.Create(
                                className: Props.context == UIContext.HUD ? "text-white" : string.Empty,
                                text: "Content")
                        }
                    ))
            });

            private void SetV0(string v) => SetV0((RishString)v);
            private void SetV2(string v) => SetV2((RishString)v);
            private void SetV6(string v) => SetV6((RishString)v);

            private void Submit() => Debug.Log(State.v2);
        }

        [RishValueType]
        public struct TextInputPlaygroundProps
        {
            public UIContext context;
        }

        [RishValueType]
        public struct TextInputPlaygroundState
        {
            public RishString v0;
            public int v1;
            public RishString v2;
            public int v3;
            public int v4;
            public int v5;
            public RishString v6;

            [Default]
            private static TextInputPlaygroundState Default => new()
            {
                v4 = -1
            };
        }
    }
}