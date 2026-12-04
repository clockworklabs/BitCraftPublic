using RishUI;

namespace BitCraft.UI.Randy
{
    // TODO: We should refactor this. It's a temporary workaround to not call Dirty on Modals every time OnModalsStateChanged and have instead a more targeted approach.
    public partial class ModalPropsWrapper<T, TP> : RishElement<ModalPropsWrapperProps, TP>, IMountingListener, IPropsListener where T : RishElement<TP>, new() where TP : struct
    {
        void IMountingListener.ElementDidMount()
        {
            UIState.OnModalsStateChanged += OnModalsUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnModalsStateChanged -= OnModalsUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetState(UIState.GetModalPropsOrDefault<TP>(Props.type));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Rish.Create<T, TP>(key: 0, props: State);

        private void OnModalsUpdate() => SetState(UIState.GetModalPropsOrDefault<TP>(Props.type));
    }

    [RishValueType]
    public struct ModalPropsWrapperProps
    {
        public ModalType type;
    }
}