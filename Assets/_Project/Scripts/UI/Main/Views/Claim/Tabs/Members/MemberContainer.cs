using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class MemberContainer : RishElement<MemberContainerProps, MemberContainerState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => ComplexContainer.Create(
                className: "w-100",
                borderDetails: RTLDetails.VeryComplex(),
                content: VStack.Create(
                    className: "p-5",
                    gap: 0,
                    children: new Children
                    {
                        HStack.Create(
                            gap: 3,
                            className: new ClassName
                            {
                                "align-items-center",
                                "justify-content-center",
                            },
                            children: new Children
                            {
                                Portrait.Create(type: State.portraitType, playerEntityId: Props.entityId),
                                VStack.Create(
                                    className:"text-middle-left",
                                    gap: 2,
                                    children: new Children
                                    {
                                        H6.Create(text: State.username, skipI18N: true),
                                        P.Create(text: State.title),
                                    })
                            }),
                        Props.content
                    }));

            private void Setup()
            {
                SetPortraitType(ClaimModalCommon.GetRentMemberPortrait(Props.claimEntityId, Props.entityId));

                var nameState = SpacetimeService.conn.Db.PlayerUsernameState.EntityId.Find(Props.entityId);
                if (nameState != null)
                {
                    SetupUsername(nameState.CensoredUsername);
                }
                else
                {
                    QueryUsername();
                }

                if (ExperienceState.TryGet(Props.entityId, out var experienceState))
                {
                    SetupTitle(experienceState);
                }
                else
                {
                    QueryTitle();
                }
            }

            private void OnPlayerUpdate(EventContext dbEvent, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupUsername(newValue.CensoredUsername);
            }

            private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupTitle(newValue);
            }

            private async void QueryUsername()
            {
                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length == 0)
                {
                    UnityEngine.Debug.LogError($"Did not find PlayerState with id {Props.entityId}");
                    return;
                }

                var censoredUsername = results[0].CensoredUsername;

                SetupUsername(censoredUsername);
            }

            private async void QueryTitle()
            {
                var results = await SpacetimeService.conn.Db.ExperienceState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length == 0)
                {
                    UnityEngine.Debug.LogError($"Did not find ExperienceState with id {Props.entityId}");
                    return;
                }

                var experienceState = results[0];

                SetupTitle(experienceState);
            }

            private void SetupUsername(string censoredUsername) => SetUsername(censoredUsername);
            private void SetupTitle(ExperienceState state) => SetTitle(ClaimModalCommon.GetMemberTitle(state?.GetBestSkill()));
        }

        [RishValueType]
        public struct MemberContainerProps
        {
            public ulong claimEntityId;
            public ulong entityId;

            public Element content;
            public Spacer contentGap;
        }

        [RishValueType]
        public struct MemberContainerState
        {
            public RishString username;
            public RishString title;
            public Portrait.Type portraitType;
        }
    }
}