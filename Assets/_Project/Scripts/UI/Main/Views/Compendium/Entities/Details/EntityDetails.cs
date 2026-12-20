using System;
using System.Globalization;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class EntityDetails : RishElement<EntityDetailsProps, EntityDetailsState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate += OnSecondaryKnowledgeUpdate;
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate += OnCraftKnowledgeUpdate;
                SpacetimeService.conn.Db.KnowledgeExtractState.OnUpdate += OnExtractKnowledgeUpdate;
                SpacetimeService.conn.Db.KnowledgeConstructionState.OnUpdate += OnConstructionKnowledgeUpdate;
                SpacetimeService.conn.Db.QuestChainState.OnInsert += OnQuestStarted;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate += OnQuestChanged;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeSecondaryState.OnUpdate -= OnSecondaryKnowledgeUpdate;
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnCraftKnowledgeUpdate;
                SpacetimeService.conn.Db.KnowledgeExtractState.OnUpdate -= OnExtractKnowledgeUpdate;
                SpacetimeService.conn.Db.KnowledgeConstructionState.OnUpdate -= OnConstructionKnowledgeUpdate;
                SpacetimeService.conn.Db.QuestChainState.OnInsert -= OnQuestStarted;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate -= OnQuestChanged;
            }

            private void RefreshRecipes(ulong entityId)
            {
                if (entityId == Player.LocalEntityId) SetRecipeRevision(State.recipeRevision + 1);
            }

            private void OnSecondaryKnowledgeUpdate(EventContext ctx, KnowledgeSecondaryState oldValue, KnowledgeSecondaryState newValue) => RefreshRecipes(newValue.EntityId);
            private void OnCraftKnowledgeUpdate(EventContext ctx, KnowledgeCraftState oldValue, KnowledgeCraftState newValue) => RefreshRecipes(newValue.EntityId);
            private void OnExtractKnowledgeUpdate(EventContext ctx, KnowledgeExtractState oldValue, KnowledgeExtractState newValue) => RefreshRecipes(newValue.EntityId);
            private void OnConstructionKnowledgeUpdate(EventContext ctx, KnowledgeConstructionState oldValue, KnowledgeConstructionState newValue) => RefreshRecipes(newValue.EntityId);
            private void OnQuestStarted(EventContext ctx, QuestChainState quest) => RefreshRecipes(quest.PlayerEntityId);
            private void OnQuestChanged(EventContext ctx, QuestChainState oldValue, QuestChainState newValue) => RefreshRecipes(newValue.PlayerEntityId);

            protected override Element Render()
            {
                var tabs = new RishList<SmallTab>();
                for (var i = 0; i < (int)EntityDetailTab.Count; i++)
                {
                    var tab = (EntityDetailTab)i;
                    tabs.Add(new SmallTab
                    {
                        title = tab.GetTitle(),
                        content = tab switch
                        {
                            EntityDetailTab.Info => InfoScreen.Create(
                                key: State.recipeRevision,
                                entityType: Props.type,
                                entityId: Props.id,
                                entityNavigationAction: OnInfoNavigation),
                            _ => InteractionList.Create(
                                key: State.recipeRevision,
                                entityType: Props.type,
                                entityId: Props.id,
                                tab: tab,
                                initialInteractionId: Props.initialInteractionId,
                                navigate: Props.entityNavigationAction)
                        }
                    });
                }

                return VScrollView.Create(
                    key: (ulong)Props.id,
                    className: "flex-grow-1",
                    children: new Children
                    {
                        VStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "text-center"
                            },
                            gap: 3,
                            children: new Children
                            {
                                Image.Create(
                                    className: "compendium-details-icon",
                                    spriteAddress: Props.iconAddress),
                                Props.tier >= 1
                                    ? H5.Create(
                                        className: $"text-tier-{(int)Props.tier}",
                                        text: Props.tag.IsEmpty
                                            ? TierFormat.LongName(Props.tier)
                                            : $"{{0}} {{1}}|~{TierFormat.LongName(Props.tier)}|~{Props.tag}")
                                    : Element.Null,
                                H3.Create(text: Props.name),
                                Props.rarity.HasValue
                                    ? H6.Create(
                                        className: $"text-{Props.rarity.Value}",
                                        text: CultureInfo.InvariantCulture.TextInfo.ToTitleCase(Props.rarity.Value.ToString()))
                                    : Element.Null,
                                Props.type != EntityType.Placeable && Props.type != EntityType.Biome ? Square.Create(
                                    radius: 2,
                                    className: new ClassName
                                    {
                                        "position-absolute",
                                        "top-0",
                                        "left-0",
                                        "p-2",
                                        "themed",
                                        "tint-sand--2"
                                    },
                                    children: BadgeLabel.Create(
                                        badge: Props.acquired ? SmallBadgeProps.Acquired : SmallBadgeProps.Unacquired,
                                        label: Props.acquired ? "Acquired" : "Unacquired")) : Element.Null,
                                Props.type != EntityType.Placeable && Props.type != EntityType.Biome ? SmallButton.Create(
                                    className: new ClassName
                                    {
                                        "position-absolute",
                                        "top-0",
                                        "right-0"
                                    },
                                    action: Sappy.CopyHyperlink,
                                    icon: BasicIcons.Link) : Element.Null,
                            }),
                        Props.type == EntityType.Resource
                            ? ResourceTrackButton.Create(Props.id)
                            : Props.type == EntityType.Building
                                ? BuildingTrackButton.Create(Props.id)
                            : Props.type == EntityType.Creature
                                ? EnemyTrackButton.Create(Props.id)
                                : Element.Null,
                        SmallTabsAutoNavigator.Create(key: (ulong)Props.initialInteractionId, className: "mt-3", gap: 1,
                            tabs: tabs, initialIndex: (int)Props.initialTab)
                    });
            }

            private void OnInfoNavigation(EntityType type, int id) => Props.entityNavigationAction?.Invoke(type, id, EntityDetailTab.Obtain, 0);

            [SapTarget]
            private void CopyHyperlink()
            {
                switch (Props.type)
                {
                    case EntityType.Item:
                        Hyperlinks.CopyItemHyperlink(Props.id, false);
                        break;
                    case EntityType.Cargo:
                        Hyperlinks.CopyCargoHyperlink(Props.id, false);
                        break;
                    case EntityType.Creature:
                        Hyperlinks.CopyEnemyHyperlink((EnemyType)Props.id, false);
                        break;
                    case EntityType.Resource:
                        Hyperlinks.CopyResourceHyperlink(Props.id, false);
                        break;
                    case EntityType.Building:
                        Hyperlinks.CopyBuildingHyperlink(Props.id, false);
                        break;
                    case EntityType.Collectible:
                        Hyperlinks.CopyCollectibleHyperlink(Props.id, false);
                        break;
                }
            }
        }

        [RishValueType]
        public struct EntityDetailsState
        {
            public ulong recipeRevision;
        }

        [RishValueType]
        public struct EntityDetailsProps
        {
            public EntityType type;
            public int id;
            public bool acquired;
            public RishString iconAddress;
            public Tier tier;
            public RishString tag;
            public RishString name;
            public Rarity? rarity;
            public EntityDetailTab initialTab;
            public int initialInteractionId;

            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }
    }
}