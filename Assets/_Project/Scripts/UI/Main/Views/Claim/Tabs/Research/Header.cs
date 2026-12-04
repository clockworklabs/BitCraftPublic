using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ClaimResearchTab
    {
        public partial class Header : RishElement<HeaderProps, HeaderState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<float> TimerId;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += OnClaimTechUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= OnClaimTechUpdate;

                TimerId.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(ClaimTechState.Get(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!ClaimTechDesc.TryGet(State.researchingId, out var claimTechDesc)) return Element.Null;

                return VStack.Create(
                    gap: 2,
                    className: "align-items-center",
                    children: new Children
                    {
                        H6.Create(text: "Currently Researching . . ."),
                        BadgeLabel.Create(
                            badge: new SmallBadgeProps(
                                color: SmallBadge.Color.Azure,
                                icon: BasicIcons.Timer
                            ),
                            label: $"{TimeFormat.Long(State.remainingResearchDuration)}"),
                        Props.localPlayerPermissions >= ClaimMemberPermissionsCode.CoOwner
                            ? SmallButton.Create(
                                label: "Stop Researching",
                                type: SmallButton.Type.Secondary,
                                action: StartCancelResearch)
                            : Element.Null
                    });
            }

            private void StartCancelResearch()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(CancelResearchOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        techId: State.researchingId,
                        closeOverlayAction: CloseOverlay));
                }
            }

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);
            private void CloseOverlay() => OnOverlay(Element.Null);

            private void OnClaimTechUpdate(EventContext dbEvent, ClaimTechState oldValue, ClaimTechState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                Setup(newValue);
            }

            private void Setup(ClaimTechState state)
            {
                SetResearchingId(state?.Researching ?? 0);

                TimerId.Stop();
                if (ClaimTechDesc.TryGet(State.researchingId, out var claimTechDesc) && claimTechDesc.ResearchTime > 0)
                {
                    var elapsed = ServerTime.CurrentTime / 1000 - (long)state.StartTimestamp.MicrosecondsSinceUnixEpoch / 1000000;
                    var remainingDuration = Mathf.Max(claimTechDesc.ResearchTime - elapsed, 0);
                    SetRemainingResearchDuration(remainingDuration);

                    TimerId = DoMotion.Tween(GetRemainingResearchDuration, SetRemainingResearchDuration, 0, remainingDuration, Ease.Linear);
                }
                else
                {
                    SetRemainingResearchDuration(0);
                }
            }

            private float GetRemainingResearchDuration() => State.remainingResearchDuration;
        }

        [RishValueType]
        public struct HeaderProps
        {
            public ulong claimEntityId;
            public ClaimMemberPermissionsCode localPlayerPermissions;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct HeaderState
        {
            public int researchingId;

            public float remainingResearchDuration;
        }
    }
}