using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRecruitmentTab : RishElement<ClaimRecruitmentTabProps>, IMountingListener, IPropsListener
    {
        private Dictionary<int, int> OpeningsCount { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ClaimRecruitmentState.OnInsert += OnClaimRecruitmentInsert;
            SpacetimeService.conn.Db.ClaimRecruitmentState.OnDelete += OnClaimRecruitmentDelete;
            SpacetimeService.conn.Db.ClaimRecruitmentState.OnUpdate += OnClaimRecruitmentUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ClaimRecruitmentState.OnInsert -= OnClaimRecruitmentInsert;
            SpacetimeService.conn.Db.ClaimRecruitmentState.OnDelete -= OnClaimRecruitmentDelete;
            SpacetimeService.conn.Db.ClaimRecruitmentState.OnUpdate -= OnClaimRecruitmentUpdate;

            OpeningsCount.Clear();
        }

        void IPropsListener.PropsDidChange()
        {
            SetupOpenings(SpacetimeService.conn.Db.ClaimRecruitmentState.Iter().Where(cr => cr.ClaimEntityId == Props.claimEntityId));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var totalOpenings = 0;
            var children = new Children();
            if (OpeningsCount.TryGetValue(SkillDesc.Any, out var anyCount) && anyCount > 0)
            {
                totalOpenings += anyCount;
                children.Add(Openings.Create(
                    key: SkillDesc.Any,
                    claimEntityId: Props.claimEntityId,
                    skillId: SkillDesc.Any,
                    localPlayerPermissions: Props.localPlayerPermissions,
                    action: OnInteraction));
            }
            foreach (var skillId in SkillDesc.ProfessionalSkillIds)
            {
                if (!OpeningsCount.TryGetValue(skillId, out var count) || count <= 0) continue;

                totalOpenings += count;
                children.Add(Openings.Create(
                    key: (ulong)skillId,
                    claimEntityId: Props.claimEntityId,
                    skillId: skillId,
                    localPlayerPermissions: Props.localPlayerPermissions,
                    action: OnInteraction));
            }

            return VStack.Create(
                className: "claim-active-tab",
                gap: 4,
                children: new Children
                {
                    HStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(className: new ClassName
                                {
                                    "flex-grow-1",
                                    "text-middle-left"
                                }, text: $"Recruitment Openings ({{0}} member slots available)|~{totalOpenings}"),
                            Props.localPlayerPermissions >= ClaimMemberPermissionsCode.CoOwner
                                ? SmallButton.Create(label: "Add New Opening", action: OnAddNewOpening)
                                : Element.Null
                        }),
                    Div.Create(
                        className: new ClassName
                        {
                            "claim-scroll-container",
                            "h-100"
                        },
                        children: VScrollView.Create(
                            className: "flex-grow-1",
                            gap: 2,
                            children: children))
                });
        }

        private void OnAddNewOpening()
        {
            using (ManagedContext.New())
            {
                OnOverlay(AddEditOpeningOverlay.Create(
                    claimEntityId: Props.claimEntityId,
                    closeOverlayAction: CloseOverlay));
            }
        }

        private void OnInteraction(ulong entityId)
        {
            using (ManagedContext.New())
            {
                if (Props.localPlayerPermissions >= ClaimMemberPermissionsCode.Officer)
                {
                    OnOverlay(AddEditOpeningOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: entityId,
                        closeOverlayAction: CloseOverlay));
                }
                else
                {
                    OnOverlay(AcceptOpeningOverlay.Create(
                        entityId: entityId,
                        closeOverlayAction: CloseOverlay
                    ));
                }
            }
        }

        private void CloseOverlay() => OnOverlay(Element.Null);

        private void OnClaimRecruitmentInsert(EventContext dbEvent, ClaimRecruitmentState insertedValue)
        {
            if (insertedValue.ClaimEntityId != Props.claimEntityId) return;

            UpdateOpenings(insertedValue.RequiredSkillId, insertedValue.RemainingStock);
        }

        private void OnClaimRecruitmentDelete(EventContext dbEvent, ClaimRecruitmentState deletedValue)
        {
            if (deletedValue.ClaimEntityId != Props.claimEntityId) return;

            UpdateOpenings(deletedValue.RequiredSkillId, -deletedValue.RemainingStock);
        }

        private void OnClaimRecruitmentUpdate(EventContext dbEvent, ClaimRecruitmentState oldValue, ClaimRecruitmentState newValue)
        {
            if (newValue.ClaimEntityId != Props.claimEntityId) return;

            var delta = newValue.RemainingStock - oldValue.RemainingStock;
            UpdateOpenings(newValue.RequiredSkillId, delta);
        }

        private void SetupOpenings(IEnumerable<ClaimRecruitmentState> openings)
        {
            foreach (var opening in openings)
            {
                UpdateOpenings(opening.RequiredSkillId, opening.RemainingStock);
            }
        }

        private void UpdateOpenings(int id, int delta)
        {
            var count = OpeningsCount.GetValueOrDefault(id, 0);
            if (count == delta)
            {
                return;
            }

            OpeningsCount[id] = count + delta;
            Dirty();
        }
    }

    [RishValueType]
    public struct ClaimRecruitmentTabProps
    {
        public ulong claimEntityId;
        public ClaimMemberPermissionsCode localPlayerPermissions;

        [IgnoreComparison]
        public Action<Element> onOverlay;
    }
}