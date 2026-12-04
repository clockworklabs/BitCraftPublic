using RishUI;
using BitCraft.UI.Randy.WorldSpace;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MinimapContextContent : RishElement<NoProps, MinimapContextContentState>, IMountingListener
    {
        private Minimap Minimap { get; set; }

        void IMountingListener.ElementDidMount()
        {
            Minimap = GetFirstAncestorOfType<Minimap>();
            if (Minimap != null)
            {
                Minimap.OnShowTrackers.Add(Sappy.SetShowTrackers);
                Minimap.OnRotation.Add(Sappy.SetRotation);
                SetShowTrackers(Minimap.CurrentShowTrackers);
                SetRotation(Minimap.CurrentRotation);
            }
        }
        void IMountingListener.ElementWillUnmount()
        {
            if (Minimap != null)
            {
                Minimap.OnShowTrackers.Remove(Sappy.SetShowTrackers);
                Minimap.OnRotation.Remove(Sappy.SetRotation);
            }
        }

        protected override Element Render() => Trackers.Create(rotation: State.rotation, showTrackers: State.showTrackers);

        [SapTarget]
        private void SetShowTrackers(bool v) => RishSetShowTrackers(v);
        [SapTarget]
        private void SetRotation(int v) => RishSetRotation(v);
    }

    [RishValueType]
    public struct MinimapContextContentState
    {
        public bool showTrackers;
        public int rotation;
    }
}