using System;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI;
using UnityEngine;

namespace BitCraft
{
    public partial class PlayerSearch : RishElement<PlayerSearchProps, PlayerSearchState>, IPropsListener<PlayerSearchProps>
    {
        public enum Size { Small, Large }

        void IPropsListener<PlayerSearchProps>.PropsDidChange(PlayerSearchProps? prev)
        {
            InitState();
        }
        void IPropsListener<PlayerSearchProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var valid = !Props.searchText.IsEmpty && Props.playerEntityId > 0;
            var invalid = !Props.searchText.IsEmpty && Props.playerEntityId <= 0;

            RishString title;
            Element portrait;
            if (valid && State.title.HasValue)
            {
                title = State.title.Value;
                portrait = Portrait.Create(type: Portrait.Type.NonClaimMember, playerEntityId: Props.playerEntityId);
            }
            else
            {
                title = null;
                portrait = Element.Null;
            }

            return VStack.Create(
                className: Props.size == Size.Large
                    ? new ClassName
                    {
                        "flex-grow-1",
                        "justify-content-center",
                        "align-items-center"
                    }
                    : ClassName.Null,
                gap: 3,
                children: new Children
                {
                    Props.size == Size.Large && valid
                        ? VStack.Create(
                            className: new ClassName { "align-items-center", "themed", "text-gold" },
                            gap: 3,
                            children: new Children
                            {
                                portrait,
                                H3.Create(text: State.username, skipI18N: true),
                                title.IsEmpty
                                    ? Element.Null
                                    : H5.Create(text: title)
                            })
                        : Element.Null,
                    SearchBar.Create(
                        value: Props.searchText,
                        invalid: invalid,
                        autoFocus: true,
                        onChange: SappyProps.SearchAction),
                    Props.size == Size.Small && valid
                        ? HStack.Create(
                            className: "align-self-center",
                            gap: 3,
                            children: new Children
                            {
                                portrait,
                                VStack.Create(
                                    className: "justify-content-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        H6.Create(text: State.username, skipI18N: true),
                                        title.IsEmpty
                                            ? Element.Null
                                            : P.Create(text: title)
                                    })
                            })
                        : Element.Null,
                    invalid
                        ? P.Create(className: "text-red", text: $"No user named '{{0}}' found.|~{Props.searchText}")
                        : Element.Null
                });
        }

        private async void InitState()
        {
            SetUsername((RishString)null);
            SetTitle((RishString?)null);

            if (Props.playerEntityId <= 0)
            {
                return;
            }

            var playerUsernameStateQuery = SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.playerEntityId}");
            var vaultStateQuery = SpacetimeService.conn.Db.VaultState.RemoteQuery($"WHERE entity_id = {Props.playerEntityId}");

            await Task.WhenAll(vaultStateQuery, playerUsernameStateQuery);

            var playerUsernameState = playerUsernameStateQuery.Result.FirstOrDefault();
            if (playerUsernameState == null) return;

            SetUsername(playerUsernameState.CensoredUsername);

            var vaultState = vaultStateQuery.Result.FirstOrDefault();

            if (vaultState == null) return;

            SetTitle(vaultState.ActiveTitle);
        }
    }

    [RishValueType]
    public struct PlayerSearchProps
    {
        public PlayerSearch.Size size;
        public RishString searchText;
        public ulong playerEntityId;

        public Action<string> searchAction;
    }

    [RishValueType]
    public struct PlayerSearchState
    {
        public RishString username;
        public RishString? title;
    }
}