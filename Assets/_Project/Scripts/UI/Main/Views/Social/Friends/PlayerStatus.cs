using BitCraft.Global;
using RishUI;
using Roots;
using UnityEngine;
using EventContext = BitCraft.Spacetime.EventContext;
using PlayerUsernameState = BitCraft.Spacetime.PlayerUsernameState;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class PlayerStatus : RishElement<NoProps, PlayerStatusState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
                SpacetimeService.global.Db.VisibilityState.OnInsert += VisibilityState_OnInsert;
                SpacetimeService.global.Db.VisibilityState.OnUpdate += VisibilityState_OnUpdate;

                Setup(PlayerUsernameState.Get(Player.LocalEntityId));
                Setup(SpacetimeService.global.Db.VisibilityState.EntityId.Find(Player.LocalEntityId));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
                SpacetimeService.global.Db.VisibilityState.OnInsert -= VisibilityState_OnInsert;
                SpacetimeService.global.Db.VisibilityState.OnUpdate -= VisibilityState_OnUpdate;
            }

            protected override Element Render()
            {
                var visibilityOptions = new RishList<DropdownOption>();
                for (int i = 0, n = VisibilityTypeExtensions.Count; i < n; i++)
                {
                    var visibility = (VisibilityType)i;
                    visibilityOptions.Add(visibility.GetName());
                }

                return ComplexContainer.Create(
                    className: new ClassName
                    {
                        "px-5",
                        "py-3"
                    },
                    borderDetails: 2,
                    content: HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            HStack.Create(
                                className: "flex-grow-1",
                                gap: 2,
                                children: new Children
                                {
                                    Image.Create(className: "social-status-portrait", renderTexture: null/*LoadRenderTexture.Get(RenderTextureName.LocalPlayer)*/),
                                    VStack.Create(
                                        className: "flex-grow-1",
                                        gap: 2,
                                        children: new Children
                                        {
                                            H6.Create(text: State.username),
                                            P.Create(text: State.visibility.GetName()),
                                            P.Create(className: "alpha-70", text: State.visibility.GetDescription()),
                                        })
                                }),
                            SmallDropdown.Create(
                                menuClassName: "social-visibility-menu",
                                placeholderIcon: BasicIcons.Eye,
                                options: visibilityOptions,
                                index: -1,
                                action: ChangeVisibility)
                        }));
            }

            private void PlayerUsernameState_OnUpdate(EventContext ctx, PlayerUsernameState oldRow, PlayerUsernameState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void VisibilityState_OnInsert(Global.EventContext ctx, Global.VisibilityState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(row);
            }
            private void VisibilityState_OnUpdate(Global.EventContext ctx, Global.VisibilityState oldRow, Global.VisibilityState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void Setup(PlayerUsernameState state) => SetUsername(state?.Username);
            private void Setup(Global.VisibilityState state) => SetVisibility(state?.Visibility ?? VisibilityType.Public);

            private static void ChangeVisibility(int v) => SpacetimeService.global.Reducers.SetVisibility((VisibilityType)v);
        }

        [RishValueType]
        public struct PlayerStatusState
        {
            public RishString username;
            public VisibilityType visibility;
        }
    }
}