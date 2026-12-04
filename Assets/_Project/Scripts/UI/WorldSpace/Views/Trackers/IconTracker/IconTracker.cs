using System;
using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class IconTracker : RishElement<IconTrackerProps>
    {
        protected override Element Render() => Tracker.Create(
            layer: Props.layer,
            trackingEntityId: Props.trackingEntityId,
            // mapZoom: Props.mapZoom,
            // infoMapZoom: Props.infoMapZoom,
            hexTile: Props.hexTile,
            detailed: Tracker.Centered(
                zoom: Props.detailedMapZoom,
                normal: Content.Create(
                    state: MapTrackerState.Normal,
                    icon: Props.icon,
                    normalColor: Props.normalColor,
                    hoveredColor: Props.hoveredColor,
                    pressedColor: Props.pressedColor),
                hovered: Content.Create(
                    state: MapTrackerState.Hovered,
                    icon: Props.icon,
                    normalColor: Props.normalColor,
                    hoveredColor: Props.hoveredColor,
                    pressedColor: Props.pressedColor),
                pressed: Content.Create(
                    state: MapTrackerState.Pressed,
                    icon: Props.icon,
                    normalColor: Props.normalColor,
                    hoveredColor: Props.hoveredColor,
                    pressedColor: Props.pressedColor)),
            mini: Tracker.Centered(
                zoom: Props.miniMapZoom,
                normal: Content.Create(
                    state: MapTrackerState.Normal,
                    mini: true,
                    icon: Props.miniIcon,
                    normalColor: Props.normalColor,
                    hoveredColor: Props.hoveredColor,
                    pressedColor: Props.pressedColor),
                hovered: Content.Create(
                    state: MapTrackerState.Hovered,
                    mini: true,
                    icon: Props.miniIcon,
                    normalColor: Props.normalColor,
                    hoveredColor: Props.hoveredColor,
                    pressedColor: Props.pressedColor),
                pressed: Content.Create(
                    state: MapTrackerState.Pressed,
                    mini: true,
                    icon: Props.miniIcon,
                    normalColor: Props.normalColor,
                    hoveredColor: Props.hoveredColor,
                    pressedColor: Props.pressedColor)),
            offScreenIcon: Props.icon,
            title: Props.title,
            subtitle: Props.subtitle,
            menu: Props.menu,
            disabled: Props.disabled,
            forceTracking: Props.forceTracking,
            hideInUnexplored: Props.hideInUnexplored,
            secondary: Props.secondary);
    }

    [RishValueType]
    public struct IconTrackerProps
    {
        public uint layer;
        public ulong trackingEntityId;
        public MapZoom detailedMapZoom;
        public MapZoom miniMapZoom;
        // public MapZoom? infoMapZoom;
        public SmallHexTile hexTile;
        public RishString title;
        public RishString subtitle;
        public Element menu;
        public bool disabled;
        public bool forceTracking;
        public bool hideInUnexplored;
        public bool secondary;

        public RishString icon;
        public RishString miniIcon;
        public RishString normalColor;
        public RishString hoveredColor;
        public RishString pressedColor;
    }
}