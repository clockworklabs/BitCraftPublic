using BitCraft.Spacetime;
using RishUI;
using UnityEngine;
using Roots;
using System.Linq;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class AchievementItem : RishElement<AchievementItemProps, AchievementItemState>, IMountingListener, IPropsListener<AchievementItemProps>
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate += OnAchievementsUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate -= OnAchievementsUpdate;

            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= OnItemDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= OnCargoDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= OnResourceDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnCraftingDiscoveriesUpdate;
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= OnExplorationChunksUpdate;
        }

        void IPropsListener<AchievementItemProps>.PropsDidChange(AchievementItemProps? prev)
        {
            if (prev.HasValue && prev.Value.id == Props.id) return;

            SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= OnItemDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= OnCargoDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= OnResourceDiscoveriesUpdate;
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnCraftingDiscoveriesUpdate;
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= OnExplorationChunksUpdate;

            SetupAchievement(KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var achievementsState) ? achievementsState : null, true);
        }
        void IPropsListener<AchievementItemProps>.PropsWillChange() { }

        protected override Element Render()
        {
            if (!AchievementDesc.TryGet(Props.id, out var achievement)) return Element.Null;

            var acquired = State.Acquired;
            var inProgress = State.Progress > 0 && !acquired;

            var skillBased = State.skillId > 0;
            var skill = skillBased ? SkillDesc.Get(State.skillId) : null;

            var checklistEntries = new RishList<ChecklistEntry>();

            if (skillBased)
            {
                checklistEntries.Add(new ChecklistEntry
                {
                    label = $"Achieve level {{0}} in {{1}}|~{State.skillLevelRequired}|~{skill.Name}",
                    check = State.skillLevel >= State.skillLevelRequired
                });
            }

            foreach (var achievementId in State.achievementsNeeded)
            {
                checklistEntries.Add(new ChecklistEntry
                {
                    label = $"Complete {{0}}|~{AchievementDesc.Get(achievementId).Name}",
                    check = Discovery.AcquiredAchievement(achievementId)
                });
            }

            foreach (var itemId in achievement.ItemDisc)
            {
                if (ItemDesc.TryGet(itemId, out var item))
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = $"Acquire {{0}}|~{item.Name}",
                        check = acquired || Discovery.AcquiredItem(itemId)
                    });
                }
                else
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = "Invalid item to acquire"
                    });
                }
            }

            foreach (var cargoId in achievement.CargoDisc)
            {
                if (CargoDesc.TryGet(cargoId, out var cargo))
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = $"Acquire {{0}}|~{cargo.Name}",
                        check = acquired || Discovery.AcquiredCargo(cargoId)
                    });
                }
                else
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = "Invalid cargo to acquire"
                    });
                }
            }

            foreach (var resourceId in achievement.ResourceDisc)
            {
                if (ResourceDesc.TryGet(resourceId, out var resource))
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = $"Acquire {{0}}|~{resource.Name}",
                        check = acquired || Discovery.AcquiredResource(resourceId)
                    });
                }
                else
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = "Invalid resource to acquire"
                    });
                }
            }

            foreach (var recipeId in achievement.CraftingDisc)
            {
                if (CraftingRecipeDesc.TryGet(recipeId, out var recipe))
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = $"Discover {{0}} recipe|~{recipe.Name}",
                        check = acquired || Discovery.DiscoveredCrafting(recipeId)
                    });
                }
                else
                {
                    checklistEntries.Add(new ChecklistEntry
                    {
                        label = "Invalid crafting recipe to discover"
                    });
                }
            }

            return SimpleContainer.Create(
                className: "p-4",
                content: HStack.Create(
                    className: "align-items-start",
                    gap: 4,
                    children: new Children
                    {
                        Props.showIcon && skillBased ? Icon.Create(symbol: skill.IconAssetName, size: 5) : Element.Null,
                        VStack.Create(
                            className: "flex-grow-1",
                            gap: 2,
                            children: new Children
                            {
                                H6.Create(text: achievement.Name),
                                inProgress
                                    ? PercentageProgressBar.Create(value: Mathf.CeilToInt(Mathf.Clamp01(State.Progress) * 100))
                                    : Element.Null,
                                P.Create(text: achievement.Description),
                                State.expanded ? Checklist.Create(entries: checklistEntries) : Element.Null,
                                checklistEntries.Count > 0
                                    ? SmallButton.Create(
                                        className: "align-self-start",
                                        label: State.expanded
                                            ? "Hide Details"
                                            : "See Details",
                                        type: SmallButton.Type.Secondary,
                                        action: ToggleExpanded)
                                    : Element.Null
                            }),
                        State.rewards.IsValid
                            ? Div.Create(
                                key: 1,
                                className: "achievement-rewards",
                                children: Grid.Create(
                                    gap: 1,
                                    alignment: Grid.Alignment.Left,
                                    children: State.rewards))
                            : Element.Null,
                        Div.Create(
                            key: 2,
                            className: new ClassName {
                                "achievement-action",
                                "mr-n4",
                                "justify-content-center",
                                "text-center"
                            },
                            children: acquired
                                ? Div.Create(
                                    className: new ClassName
                                    {
                                        "btn-right-large",
                                        "align-self-center",
                                        "overflow-hidden"
                                    },
                                    children: Image.Create(
                                        spriteAddress: "UI/button-primary",
                                        className: new ClassName
                                        {
                                            "btn-large",
                                            "text-middle-center",
                                            "align-items-center",
                                            "justify-content-center",
                                            "align-self-center",
                                            "themed",
                                            "tint-mint--2",
                                            "text-mint",
                                            "dm-text-green",
                                            "pointer-detection"
                                        }, children: HStack.Create(
                                            className: "align-items-center",
                                            gap: 2,
                                            children: new Children
                                            {
                                                Icon.Create(
                                                    size: 2,
                                                    symbol: BasicIcons.Check),
                                                H5.Create(text: "Complete")
                                            })))
                                : State is { Progress: >= 1, requisitesMet: true }
                                    ? RightLargeButton.Create(icon: BasicIcons.Check, label: "Collect", action: Claim)
                                    : H5.Create(
                                        className: !inProgress ? "alpha-3" : string.Empty,
                                        text: inProgress ? "In Progress" : "Not Started"))
                    }));
        }

        private void Claim()
        {
            if (State.Acquired)
            {
                return;
            }
            RequestManager.Shared.ClaimAchievement(Props.id);
        }

        private void OnAchievementsUpdate(EventContext dbEvent, KnowledgeAchievementState oldValue, KnowledgeAchievementState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupAchievement(newValue);
        }

        private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupSkillLevel();
        }

        private void OnExplorationChunksUpdate(EventContext dbEvent, ExplorationChunksStateV2 oldValue, ExplorationChunksStateV2 newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupChunksCount();
        }

        private void OnItemDiscoveriesUpdate(EventContext dbEvent, KnowledgeItemState oldValue, KnowledgeItemState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupItemsCount();
        }
        private void OnCargoDiscoveriesUpdate(EventContext dbEvent, KnowledgeCargoState oldValue, KnowledgeCargoState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupCargosCount();
        }
        private void OnResourceDiscoveriesUpdate(EventContext dbEvent, KnowledgeResourceState oldValue, KnowledgeResourceState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupResourcesCount();
        }
        private void OnCraftingDiscoveriesUpdate(EventContext dbEvent, KnowledgeCraftState oldValue, KnowledgeCraftState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupRecipesCount();
        }

        private void SetupAchievement(KnowledgeAchievementState achievementsState, bool subscribe = false)
        {
            var knowledgeState = KnowledgeState.Unknown;
            if (achievementsState != null)
            {
                foreach (var entry in achievementsState.Entries)
                {
                    if (entry.Id == Props.id)
                    {
                        knowledgeState = entry.State;
                        break;
                    }
                }
            }

            SetKnowledgeState(knowledgeState);

            if (!AchievementDesc.TryGet(Props.id, out var achievement))
            {
                return;
            }

            using (ManagedContext.New())
            {
                var rewards = new Children();

                if (achievement.PointsReward > 0)
                {
                    rewards.Add(AbstractFrame.Create(
                        size: AbstractFrame.Size.Medium,
                        rarity: Rarity.Epic(),
                        icon: Icon.Create(size: 3, symbol: BasicIcons.Chalice),
                        quantity: achievement.PointsReward));
                }

                foreach (var id in achievement.CollectibleRewards)
                {
                    rewards.Add(CollectibleInstance.Create(id: id, quantity: 1));
                }

                SetRewards(rewards);
            }

            if (knowledgeState is KnowledgeState.Acquired)
            {
                return;
            }

            using (ManagedContext.New())
            {
                SetAchievementsNeeded(achievement.Requisites);
            }

            var requisitesMet = true;
            foreach (var id in achievement.Requisites)
            {
                requisitesMet &= Discovery.AcquiredAchievement(id);
            }
            SetRequisitesMet(requisitesMet);

            var skillId = achievement.SkillId;
            SetSkillId(skillId);
            if (skillId > 0)
            {
                var skillLevelRequirement = achievement.SkillLevel;
                SetSkillLevelRequired(skillLevelRequirement);
                if (skillLevelRequirement > 0)
                {
                    if (subscribe)
                    {
                        SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
                    }

                    SetupSkillLevel();
                }
                else
                {
                    SetSkillLevel(0);
                }
            }
            else
            {
                SetSkillLevelRequired(0);
                SetSkillLevel(0);
            }

            var itemsNeeded = achievement.ItemDisc?.Count ?? 0;
            SetItemsNeeded(itemsNeeded);
            if (itemsNeeded > 0)
            {
                if (subscribe)
                {
                    SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate += OnItemDiscoveriesUpdate;
                }

                SetupItemsCount(achievement);
            }
            else
            {
                SetItemsCount(0);
            }
            var cargosNeeded = achievement.CargoDisc?.Count ?? 0;
            SetCargosNeeded(cargosNeeded);
            if (cargosNeeded > 0)
            {
                if (subscribe)
                {
                    SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate += OnCargoDiscoveriesUpdate;
                }

                SetupCargosCount(achievement);
            }
            else
            {
                SetCargosCount(0);
            }
            var resourcesNeeded = achievement.ResourceDisc?.Count ?? 0;
            SetResourcesNeeded(resourcesNeeded);
            if (resourcesNeeded > 0)
            {
                if (subscribe)
                {
                    SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate += OnResourceDiscoveriesUpdate;
                }

                SetupResourcesCount(achievement);
            }
            else
            {
                SetResourcesCount(0);
            }
            var recipesNeeded = achievement.CraftingDisc?.Count ?? 0;
            SetRecipesNeeded(recipesNeeded);
            if (recipesNeeded > 0)
            {
                if (subscribe)
                {
                    SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate += OnCraftingDiscoveriesUpdate;
                }

                SetupRecipesCount(achievement);
            }
            else
            {
                SetRecipesCount(0);
            }

            var chunksNeeded = achievement.ChunksDiscovered;
            SetChunksNeeded(chunksNeeded);
            var chunksPctNeeded = (int)(achievement.PctChunksDiscovered * 100f);
            SetChunksPctNeeded(chunksPctNeeded);
            if (chunksNeeded > 0 || chunksPctNeeded >= 0)
            {
                if (subscribe)
                {
                    SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate += OnExplorationChunksUpdate;
                }

                SetupChunksCount(achievement);
            }
            else
            {
                SetChunksCount(0);
            }
        }

        private void SetupSkillLevel()
        {
            var player = Player.Local;
            if (player == null)
            {
                SetSkillLevel(0);
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
                return;
            }

            var experienceStacks = player.Experience?.ExperienceStacks;
            if (experienceStacks == null)
            {
                SetSkillLevel(0);
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
                return;
            }

            var skillLevel = 0;
            foreach (var stack in experienceStacks)
            {
                if (stack.Skill.Id != State.skillId)
                {
                    continue;
                }

                skillLevel = stack.Level;
            }

            SetSkillLevel(skillLevel);

            if (skillLevel >= State.skillLevelRequired)
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            }
        }

        private void SetupItemsCount() => SetupItemsCount(AchievementDesc.Get(Props.id));
        private void SetupItemsCount(AchievementDesc achievement)
        {
            if (achievement == null)
            {
                SetItemsCount(0);
                SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= OnItemDiscoveriesUpdate;
                return;
            }

            var count = 0;
            foreach (var id in achievement.ItemDisc)
            {
                if (Discovery.AcquiredItem(id))
                {
                    count += 1;
                }
            }

            SetItemsCount(count);

            if (count >= State.itemsNeeded)
            {
                SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= OnItemDiscoveriesUpdate;
            }
        }
        private void SetupCargosCount() => SetupCargosCount(AchievementDesc.Get(Props.id));
        private void SetupCargosCount(AchievementDesc achievement)
        {
            if (achievement == null)
            {
                SetCargosCount(0);
                SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= OnCargoDiscoveriesUpdate;
                return;
            }

            var count = 0;
            foreach (var id in achievement.CargoDisc)
            {
                if (Discovery.AcquiredCargo(id))
                {
                    count += 1;
                }
            }

            SetCargosCount(count);

            if (count >= State.cargosNeeded)
            {
                SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= OnCargoDiscoveriesUpdate;
            }
        }
        private void SetupResourcesCount() => SetupResourcesCount(AchievementDesc.Get(Props.id));
        private void SetupResourcesCount(AchievementDesc achievement)
        {
            if (achievement == null)
            {
                SetResourcesCount(0);
                SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= OnResourceDiscoveriesUpdate;
                return;
            }

            var count = 0;
            foreach (var id in achievement.CargoDisc)
            {
                if (Discovery.AcquiredResource(id))
                {
                    count += 1;
                }
            }

            SetResourcesCount(count);

            if (count >= State.resourcesNeeded)
            {
                SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= OnResourceDiscoveriesUpdate;
            }
        }
        private void SetupRecipesCount() => SetupRecipesCount(AchievementDesc.Get(Props.id));
        private void SetupRecipesCount(AchievementDesc achievement)
        {
            if (achievement == null)
            {
                SetRecipesCount(0);
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnCraftingDiscoveriesUpdate;
                return;
            }

            var count = 0;
            foreach (var id in achievement.CraftingDisc)
            {
                if (Discovery.DiscoveredCrafting(id))
                {
                    count += 1;
                }
            }

            SetRecipesCount(count);

            if (count >= State.resourcesNeeded)
            {
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnCraftingDiscoveriesUpdate;
            }
        }

        private void SetupChunksCount() => SetupChunksCount(AchievementDesc.Get(Props.id));

        private void SetupChunksCount(AchievementDesc achievement)
        {
            if (achievement == null)
            {
                SetChunksCount(0);
                SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate += OnExplorationChunksUpdate;
                return;
            }

            var chunksCount = SpacetimeService.conn.Db.ExplorationChunksStateV2.EntityId.Find(Player.LocalEntityId)?.AchievementExploredChunksCount ?? 0;
            var worldAchievementChunkCount = RegionExplorationInfo.AchievementWorldChunkCount;
            var chunksPctCount = worldAchievementChunkCount > 0
                ? (int)(chunksCount * 100f / worldAchievementChunkCount)
                : 0;

            SetChunksCount(chunksCount);

            if (chunksCount >= State.chunksNeeded || chunksPctCount >= State.chunksPctNeeded)
            {
                SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= OnExplorationChunksUpdate;
            }
        }


        private void ToggleExpanded() => SetExpanded(!State.expanded);
    }

    [RishValueType]
    public struct AchievementItemProps
    {
        public int id;
        public bool showIcon;
    }

    [RishValueType]
    public struct AchievementItemState
    {
        public KnowledgeState knowledgeState;
        public RishList<int> achievementsNeeded;
        public bool requisitesMet;
        public int skillId;
        public int skillLevel;
        public int skillLevelRequired;
        public int itemsCount;
        public int itemsNeeded;
        public int cargosCount;
        public int cargosNeeded;
        public int resourcesCount;
        public int resourcesNeeded;
        public int recipesCount;
        public int recipesNeeded;
        public int chunksCount;
        public int chunksNeeded;
        public int chunksPctNeeded;
        public Children rewards;
        public bool expanded;

        public bool Acquired => knowledgeState == KnowledgeState.Acquired;

        public int DiscoveriesCount => itemsCount + cargosCount + resourcesCount + recipesCount;
        public int DiscoveriesNeeded => itemsNeeded + cargosNeeded + resourcesNeeded + recipesNeeded;
        public float Progress
        {
            get
            {
                if (Acquired)
                {
                    return 1f;
                }

                return AchievementDesc.Progress(achievementsNeeded.ToList(), skillId, skillLevel, skillLevelRequired, DiscoveriesCount, DiscoveriesNeeded, chunksCount, chunksNeeded, chunksPctNeeded);
            }
        }
    }
}