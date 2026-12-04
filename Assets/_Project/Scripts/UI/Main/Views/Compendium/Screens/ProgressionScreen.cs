using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ProgressionScreen : RishElement<ProgressionScreenProps, ProgressionScreenState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetSelectedId(Props.initialSelectedId);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => HStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    ProgressionSelector.Create(selectedId: State.selectedId, onSelection: SappyState.SetSelectedId),
                    State.selectedId != 0
                        ? ProgressionDetails.Create(
                            key: (ulong)State.selectedId,
                            id: State.selectedId)
                        : Element.Null
                });
        }

        [RishValueType]
        public struct ProgressionScreenProps
        {
            public int initialSelectedId;
        }

        [RishValueType]
        public struct ProgressionScreenState
        {
            public int selectedId;
        }
    }
}