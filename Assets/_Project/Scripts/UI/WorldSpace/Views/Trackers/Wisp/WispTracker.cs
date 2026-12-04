using BitCraft.Onboarding;
using Motion;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WispTracker : RishElement<WispTrackerProps, WispTrackerState>, IMountingListener
    {
        private CountdownId UpdateCountdown { get; set; }

        void IMountingListener.ElementDidMount()
        {
            Companion.OnPoofIn += Sappy.OnPoofIn;
            Companion.OnPoofOut += Sappy.OnPoofOut;

            UpdateHexTile();
        }

        void IMountingListener.ElementWillUnmount()
        {
            Companion.OnPoofIn -= Sappy.OnPoofIn;
            Companion.OnPoofOut -= Sappy.OnPoofOut;

            UpdateCountdown.Stop();
        }

        protected override Element Render()
        {
            if (!Props.show || !State.hexTile.HasValue) return Element.Null;

            return CircularTracker.Create(
                layer: 9,
                hexTile: State.hexTile.Value,
                icon: SimplifiedIcons.Tutorials,
                forceTracking: true,
                detailedMapZoom: MapZoom.Map | MapZoom.Minimap,
                miniMapZoom: MapZoom.Minimap);
        }

        [SapTarget]
        private void OnPoofIn(Vector3 _) => UpdateHexTile();
        [SapTarget]
        private void OnPoofOut(Vector3 _) => UpdateHexTile();

        private void UpdateHexTile()
        {
            UpdateCountdown.Stop();
            if (Companion.GetTargetCoordinates(out var hexTile))
            {
                SetHexTile(hexTile);
                UpdateCountdown = DoMotion.Countdown(0.2f, UpdateHexTile);
            }
            else
            {
                SetHexTile(null);
            }
        }
    }

    [RishValueType]
    public struct WispTrackerProps
    {
        public bool show;
    }

    [RishValueType]
    public struct WispTrackerState
    {
        public SmallHexTile? hexTile;
    }
}