using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class EnemyTarget : RishElement<EnemyTargetProps, EnemyTargetState>, IMountingListener, IPropsListener
        {
            public enum ThreatLevel { Unaware, Aware, Attacking }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthUpdate;
                SpacetimeService.conn.Db.HealthState.OnDelete += OnHealthDelete;
                SpacetimeService.conn.Db.ThreatState.OnInsert += OnThreatStateInsert;
                SpacetimeService.conn.Db.ThreatState.OnDelete += OnThreatStateDelete;
                SpacetimeService.conn.Db.ThreatState.OnUpdate += OnThreatStateUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate -= OnHealthUpdate;
                SpacetimeService.conn.Db.HealthState.OnDelete -= OnHealthDelete;
                SpacetimeService.conn.Db.ThreatState.OnInsert -= OnThreatStateInsert;
                SpacetimeService.conn.Db.ThreatState.OnDelete -= OnThreatStateDelete;
                SpacetimeService.conn.Db.ThreatState.OnUpdate -= OnThreatStateUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupStaticData(EnemyState.Get(Props.entityId));
                SetupHealth(HealthState.Get(Props.entityId));
                SetupToolbelt(InventoryState.GetByOwner(Player.LocalEntityId, Player.ToolbeltInventoryIndex));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!State.health.HasValue) return Element.Null;

                PropertyProps secondaryInfo;
                if (State.requiredToolType > 0)
                {
                    var sufficed = State.playerToolTier >= State.requiredToolTypeTier;

                    secondaryInfo = new PropertyProps
                    {
                        text = $"{{0}} {{1}}|~{State.requiredToolTypeName}|~{TierFormat.LongName(State.requiredToolTypeTier)}",
                        icon = sufficed ? BasicIcons.Check : BasicIcons.Cross,
                        iconColor = sufficed ? Property.IconColor.Positive : Property.IconColor.Negative
                    };
                }
                else
                {
                    var sufficed = State.playerToolTier > 0;

                    secondaryInfo = new PropertyProps
                    {
                        text = "Weapon",
                        icon = sufficed ? BasicIcons.Check : BasicIcons.Cross,
                        iconColor = sufficed ? Property.IconColor.Positive : Property.IconColor.Negative
                    };
                }

                return AbstractTarget.Create(
                    entityId: Props.entityId,
                    portrait: ConceptPortrait.Create(conceptFrame: CreatureConcept.Create(enemyType: State.enemyType)),
                    name: State.name,
                    progressBar: HealthProgressBar.Create(value: State.health.Value, total: State.maxHealth, entityId: Props.entityId),
                    primaryInfo: State.tier > 0 ? $"{{0}} - {{1}}|~{TierFormat.LongName(State.tier)}|~{State.tag}" : State.tag,
                    secondaryInfo1: secondaryInfo,
                    badge: State.threatLevel switch
                    {
                        ThreatLevel.Unaware => Element.Null,
                        ThreatLevel.Aware => BadgeLabel.Create(
                            badge: new SmallBadgeProps
                            {
                                icon = BasicIcons.Eye,
                                color = SmallBadge.Color.Yellow
                            },
                            label: "Aware",
                            backgroundFill: true),
                        ThreatLevel.Attacking => BadgeLabel.Create(
                            badge: new SmallBadgeProps
                            {
                                icon = BasicIcons.CrossSwords,
                                color = SmallBadge.Color.Red
                            },
                            label: "Attacking",
                            backgroundFill: true)
                    },
                    buffsEntityId: Props.entityId);
            }

            private void OnHealthUpdate(EventContext ctx, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupHealth(newValue);
            }
            private void OnHealthDelete(EventContext ctx, HealthState deletedValue)
            {
                if (deletedValue.EntityId != Props.entityId) return;

                SetupHealth(null);
            }

            private void OnThreatStateInsert(EventContext ctx, ThreatState newValue)
            {
                if (Props.entityId != newValue.EntityId) return;
            }
            private void OnThreatStateDelete(EventContext ctx, ThreatState oldValue)
            {
                if (Props.entityId != oldValue.EntityId) return;
            }
            private void OnThreatStateUpdate(EventContext ctx, ThreatState oldValue, ThreatState newValue)
            {
                if (Props.entityId != newValue.EntityId) return;

                SetupThreat(newValue);
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != Player.ToolbeltInventoryIndex) return;

                SetupToolbelt(newValue);
            }

            private void SetupStaticData(EnemyState state)
            {
                var enemyType = state.EnemyType;
                SetEnemyType(enemyType);

                string name, tag;
                Tier tier;
                int maxHealth;
                bool huntable;
                if (EnemyDesc.TryGet(enemyType, out var description))
                {
                    name = description.Name;
                    tag = description.Tag;
                    tier = description.Tier;
                    maxHealth = description.MaxHealth;
                    huntable = description.Huntable;
                }
                else
                {
                    name = null;
                    tag = null;
                    tier = default;
                    maxHealth = 0;
                    huntable = false;
                }

                SetName(name);
                SetTag(tag);
                SetTier(tier);
                SetMaxHealth(maxHealth);
                ToolTypeDesc toolTypeDesc;
                toolTypeDesc = huntable ? SpacetimeService.conn.Db.ToolTypeDesc.SkillId.Find((int)SkillType.Hunting) : null;

                SetRequiredToolType(toolTypeDesc?.Id ?? 0);
                SetRequiredToolTypeName(toolTypeDesc?.Name); // Maybe hardcode "bow" for now?
                SetRequiredToolTypeTier(tier); // Same as creature tier
            }

            private void SetupHealth(HealthState state) => SetHealth(state != null ? Mathf.CeilToInt(state.Health) : null);

            private void SetupThreat(ThreatState state)
            {
                ThreatLevel level;
                if (state == null || state.TargetEntityId != Player.LocalEntityId)
                {
                    level = ThreatLevel.Unaware;
                }
                else if (state.Threat <= 0)
                {
                    level = ThreatLevel.Aware;
                }
                else
                {
                    level = ThreatLevel.Attacking;
                }

                SetThreatLevel(level);
            }

            private void SetupToolbelt(InventoryState state)
            {
                var pocketIndex = State.requiredToolType > 0
                    ? State.requiredToolType - 1
                    : InventoryState.WeaponPocketIndex;
                var content = state.Pockets[pocketIndex].Contents;
                int toolTier;
                if (content != null)
                {
                    if (State.requiredToolType > 0)
                    {
                        toolTier = ToolDesc.TryGet(content.ItemId, out var toolDesc) ? toolDesc.Level : 0;
                    }
                    else
                    {
                        toolTier = WeaponDesc.TryGet(content.ItemId, out var weaponDesc) ? weaponDesc.Tier : 0;
                    }
                }
                else
                {
                    toolTier = 0;
                }

                SetPlayerToolTier(toolTier);
            }
        }

        [RishValueType]
        public struct EnemyTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct EnemyTargetState
        {
            public EnemyType enemyType;

            public RishString name;
            public Tier tier;
            public RishString tag;
            public int maxHealth;
            public int requiredToolType;
            public int requiredToolTypeTier;
            public RishString requiredToolTypeName;

            public int? health;
            public int playerToolTier;

            public EnemyTarget.ThreatLevel threatLevel;
        }
    }
}