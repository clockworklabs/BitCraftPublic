using System;
using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Tracker
    {
        public partial class SimpleMenu : RishElement<SimpleMenuProps>
        {
            protected override Element Render() => Menu.Create(
                entityId: Props.entityId,
                hexTile: Props.hexTile,
                title: Props.title,
                subtitle: Props.subtitle,
                customTracking: Props.customTracking,
                actions: Props.actionLabel.IsEmpty ? Element.Null : SmallButton.Create(action: SappyProps.Action, label: Props.actionLabel));
        }

        [RishValueType]
        public struct SimpleMenuProps
        {
            public ulong entityId;
            public SmallHexTile? hexTile;

            public bool customTracking;

            public RishString title;
            public RishString subtitle;

            public RishString actionLabel;
            public Action action;
        }
    }
}