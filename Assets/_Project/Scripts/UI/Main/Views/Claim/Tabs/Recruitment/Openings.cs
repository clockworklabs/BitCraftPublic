using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRecruitmentTab
    {
        public partial class Openings : RishElement<OpeningsProps, OpeningsState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
                SpacetimeService.conn.Db.ClaimRecruitmentState.OnInsert += OnClaimRecruitmentInsert;
                SpacetimeService.conn.Db.ClaimRecruitmentState.OnDelete += OnClaimRecruitmentDelete;
                SpacetimeService.conn.Db.ClaimRecruitmentState.OnUpdate += OnClaimRecruitmentUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
                SpacetimeService.conn.Db.ClaimRecruitmentState.OnInsert -= OnClaimRecruitmentInsert;
                SpacetimeService.conn.Db.ClaimRecruitmentState.OnDelete -= OnClaimRecruitmentDelete;
                SpacetimeService.conn.Db.ClaimRecruitmentState.OnUpdate -= OnClaimRecruitmentUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupLocalPlayerLevel(ExperienceState.Get(Player.LocalEntityId));
                SetupOpenings();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!SkillDesc.TryGet(Props.skillId, out var skillDesc)) return Element.Null;

                return SimpleContainer.Create(
                    className: "p-4",
                    content: HStack.Create(
                        gap: 3,
                        className: new ClassName
                        {
                            "w-100",
                        },
                        children: new Children
                        {
                            HStack.Create(
                                gap: 3,
                                className: new ClassName
                                {
                                    "recruit-group-skill-title",
                                    "align-items-center"
                                },
                                children: new Children
                                {
                                    Icon.Create(
                                        size: 7,
                                        symbol: Props.skillId == SkillDesc.Any ?
                                            BasicIcons.SmallProfession :
                                            skillDesc.IconAssetName),
                                   VStack.Create(
                                       gap: 2,
                                       className: "flex-grow-1",
                                       children: new Children
                                       {
                                           H5.Create(text: Props.skillId == SkillDesc.Any ? "Any Profession" : skillDesc.Name),
                                           P.Create(text: $"{{0}} openings|~{State.totalOpenings}")
                                       })
                                }),

                            FixedGrid.Create(
                                classNameHorizontal: new ClassName
                                {
                                    "align-items-md-start",
                                    "recruitment-opening-tiles"
                                },
                                className: new ClassName
                                {
                                    "recruit-group-grid",
                                    "recruitment-opening-tiles"
                                },
                                gapHorizontal: 2,
                                gapVertical: 2,
                                maxColumns: 4,
                                children: State.openings)
                        }));
            }

            private void OnAction(ulong entityId) => Props.action?.Invoke(entityId);

            private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetupLocalPlayerLevel(newValue);
            }

            private void SetupLocalPlayerLevel(ExperienceState state)
            {
                var stacks = state?.ExperienceStacks;
                int level;
                if (stacks == null)
                {
                    level = 0;
                }
                else if (Props.skillId == SkillDesc.Any)
                {
                    level = stacks.Max(a => a.Level);
                }
                else
                {
                    level = stacks.FirstOrDefault(a => a.SkillId == Props.skillId)?.Level ?? 0;
                }

                if (level == State.localPlayerLevel)
                {
                    return;
                }

                SetLocalPlayerLevel(level);
                SetupOpenings();
            }

            private void OnClaimRecruitmentInsert(EventContext dbEvent, ClaimRecruitmentState insertedValue)
            {
                if (insertedValue.ClaimEntityId != Props.claimEntityId || insertedValue.RequiredSkillId != Props.skillId)
                {
                    return;
                }

                SetupOpenings();
            }

            private void OnClaimRecruitmentDelete(EventContext dbEvent, ClaimRecruitmentState deletedValue)
            {
                if (deletedValue.ClaimEntityId != Props.claimEntityId || deletedValue.RequiredSkillId != Props.skillId)
                {
                    return;
                }

                SetupOpenings();
            }

            private void OnClaimRecruitmentUpdate(EventContext dbEvent, ClaimRecruitmentState oldValue, ClaimRecruitmentState newValue)
            {
                if (newValue.ClaimEntityId != Props.claimEntityId || newValue.RequiredSkillId != Props.skillId)
                {
                    return;
                }

                SetupOpenings();
            }

            private void SetupOpenings()
            {
                var claimDesc = ClaimState.Get(Props.claimEntityId);
                var hasSkill = SkillDesc.TryGet(Props.skillId, out _);
                if (claimDesc == null || !hasSkill && Props.skillId != SkillDesc.Any)
                {
                    SetOpenings(Children.Null);
                    SetTotalOpenings(0);
                    return;
                }

                using (ManagedContext.New())
                {
                    var children = new Children();
                    var totalCount = 0;

                    var openings = SpacetimeService.conn.Db.ClaimRecruitmentState.Iter()
                        .Where(crs => crs.ClaimEntityId == Props.claimEntityId)
                        .Where(a => a.RequiredSkillId == Props.skillId).ToList();
                    openings.Sort((a, b) =>
                        (a.RequiredSkillLevel < State.localPlayerLevel && a.RemainingStock > 0 ? 0 : 1000) -
                        (b.RequiredSkillLevel < State.localPlayerLevel && b.RemainingStock > 0 ? 0 : 1000) +
                        (a.RequiredSkillLevel - b.RequiredSkillLevel));

                    foreach (var opening in openings)
                    {
                        var requiredLevel = opening.RequiredSkillLevel;
                        var count = opening.RemainingStock;

                        children.Add(Tile.Create(
                            key: (ulong)requiredLevel,
                            entityId: opening.EntityId,
                            requiredLevel: requiredLevel,
                            count: count,
                            localPlayerLevel: State.localPlayerLevel,
                            localPlayerPermissions: Props.localPlayerPermissions,
                            action: OnAction));

                        totalCount += count;
                    }

                    SetOpenings(children);
                    SetTotalOpenings(totalCount);
                }
            }
        }

        [RishValueType]
        public struct OpeningsProps
        {
            public ulong claimEntityId;
            public int skillId;
            public ClaimMemberPermissionsCode localPlayerPermissions;

            [IgnoreComparison]
            public Action<ulong> action;
        }

        [RishValueType]
        public struct OpeningsState
        {
            public int localPlayerLevel;
            public int totalOpenings;
            public Children openings;

            [Default]
            private static OpeningsState Default => new() { localPlayerLevel = -1 };
        }
    }
}