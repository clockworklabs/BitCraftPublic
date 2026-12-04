using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class BuildingTarget : RishElement<BuildingTargetProps, BuildingTargetState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += OnBuildingNicknameInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += OnBuildingNicknameUpdate;
                SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= OnBuildingNicknameInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= OnBuildingNicknameUpdate;
                SpacetimeService.conn.Db.HealthState.OnUpdate -= OnHealthUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupStaticData(BuildingState.Get(Props.entityId));
                SetupNickname(BuildingNicknameState.Get(Props.entityId));
                SetupHealth(HealthState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var name = State.nickname.IsEmpty ? State.name : State.nickname;
                var portrait = ConceptPortrait.Create(
                    conceptFrame: BuildingConcept.Create(id: State.descriptionId, doNotDisplayUnacquiredBadge: true));
                var primaryInfo = State.tier > 0 ? TierFormat.LongName(State.tier) : null;
                var healthBar = State.health >= 0 ? HealthProgressBar.Create(value: State.health, total: State.maxHealth) : Element.Null;

                if (!BuildingDesc.TryGet(State.descriptionId, out var desc)) return Element.Null;

                if (desc.HasCategory(BuildingCategory.Crafting))
                {
                    return CraftingBuildingTarget.Create(
                        entityId: Props.entityId,
                        portrait: portrait,
                        name: name,
                        primaryInfo: primaryInfo,
                        healthBar: healthBar);
                }
                if (desc.HasCategory(BuildingCategory.Storage))
                {
                    return StorageBuildingTarget.Create(
                        entityId: Props.entityId,
                        portrait: portrait,
                        name: name,
                        primaryInfo: primaryInfo,
                        healthBar: healthBar);
                }
                if (desc.HasCategory(BuildingCategory.TerrraformingBase))
                {
                    return DigSiteBuildingTarget.Create(
                        entityId: Props.entityId,
                        portrait: portrait,
                        name: name,
                        primaryInfo: primaryInfo);
                }

                return AbstractTarget.Create(
                    entityId: Props.entityId,
                    portrait: portrait,
                    name: name,
                    progressBar: healthBar,
                    primaryInfo: primaryInfo);
            }

            private void OnBuildingNicknameInsert(EventContext ctx, BuildingNicknameState insertedValue)
            {
                if (insertedValue.EntityId != Props.entityId) return;

                SetupNickname(insertedValue);
            }
            private void OnBuildingNicknameUpdate(EventContext ctx, BuildingNicknameState oldValue, BuildingNicknameState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupNickname(newValue);
            }

            private void OnHealthUpdate(EventContext ctx, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupHealth(newValue);
            }

            private void SetupStaticData(BuildingState state)
            {
                var id = state.BuildingDescriptionId;
                SetDescriptionId(id);

                string name;
                Tier tier;
                int maxHealth;
                if (BuildingDesc.TryGet(id, out var description))
                {
                    name = description.Name;
                    tier = description.Level;
                    maxHealth = description.MaxHealth;
                }
                else
                {
                    name = null;
                    tier = default;
                    maxHealth = 0;
                }

                SetName(name);
                SetTier(tier);
                SetMaxHealth(maxHealth);
            }

            private void SetupNickname(BuildingNicknameState state) => SetNickname(state?.Nickname);

            private void SetupHealth(HealthState state) => SetHealth(Mathf.CeilToInt(state?.Health ?? 0));
        }

        [RishValueType]
        public struct BuildingTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct BuildingTargetState
        {
            public RishString nickname;

            public int descriptionId;
            public RishString name;
            public Tier tier;
            public int maxHealth;

            public int health;
        }
    }
}