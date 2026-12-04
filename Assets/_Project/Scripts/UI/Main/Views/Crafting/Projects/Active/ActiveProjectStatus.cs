using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ActiveProjectStatus : RishElement<ActiveProjectStatusProps>
        {
            public enum State { None, Paused, Crafting, Completed }

            protected override Element Render() => Props.state switch
            {
                State.None => Element.Null,
                State.Paused => SmallButton.Create(
                    action: Sappy.OnResume,
                    type: Props.hovered ? SmallButton.Type.Primary : SmallButton.Type.Secondary,
                    icon: BasicIcons.Durability),
                State.Crafting => Spritesheet.Create(
                    className: new ClassName
                    {
                        "project-status",
                        "themed",
                        Props.hovered
                            ? "tint-paper"
                            : "tint-azure"
                    },
                    spriteAddress: "active-crafting-in-progress",
                    frames: 16,
                    framesPerSecond: 30,
                    loop: true),
                State.Completed => SmallButton.Create(
                    action: Sappy.OnClaim,
                    icon: BasicIcons.Store)
            };

            [SapTarget]
            private void OnClaim() => RequestManager.Shared.CollectCraft(Props.entityId, Props.recipeId);

            [SapTarget]
            private void OnResume() => RequestManager.Shared.ContinueCraft(Props.entityId);
        }

        [RishValueType]
        public struct ActiveProjectStatusProps
        {
            public ActiveProjectStatus.State state;
            public ulong entityId;
            public ulong buildingEntityId;
            public int recipeId;
            public bool hovered;
        }
    }
}