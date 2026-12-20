using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class PlaceableTarget : RishElement<PlaceableTargetProps, PlaceableTargetState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate += HealthState_OnUpdate;
                SpacetimeService.conn.Db.HealthState.OnDelete += HealthState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.HealthState.OnUpdate -= HealthState_OnUpdate;
                SpacetimeService.conn.Db.HealthState.OnDelete -= HealthState_OnDelete;
            }

            void IPropsListener.PropsDidChange()
            {
                if (!PlaceableState.TryGet(Props.entityId, out var placeable))
                {
                    SetHealth(null);
                    SetDescriptionId(0);
                    SetName(null);
                    SetTier(default);
                    SetTag(null);
                    SetMaxHealth(0);
                    return;
                }

                SetupStaticData(placeable);
                SetupHealth(HealthState.Get(Props.entityId));
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (State.descriptionId <= 0 || State.health == null)
                {
                    return Element.Null;
                }

                string primaryInfo;
                if (State.tag.IsEmpty)
                {
                    primaryInfo = State.tier > 0 ? TierFormat.LongName(State.tier) : null;
                }
                else
                {
                    var tag = State.tag.ToString();
                    primaryInfo = State.tier > 0 ? $"{{0}} - {{1}}|~{TierFormat.LongName(State.tier)}|~{tag}" : tag;
                }

                return AbstractTarget.Create(
                    entityId: Props.entityId,
                    portrait: ConceptPortrait.Create(conceptFrame: PlaceableConcept.Create(id: State.descriptionId)),
                    name: State.name,
                    progressBar: HealthProgressBar.Create(value: State.health.Value, total: State.maxHealth),
                    primaryInfo: primaryInfo);
            }

            private void HealthState_OnUpdate(EventContext ctx, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupHealth(newValue);
            }

            private void HealthState_OnDelete(EventContext ctx, HealthState deletedValue)
            {
                if (deletedValue.EntityId != Props.entityId) return;

                SetupHealth(null);
            }

            private void SetupStaticData(PlaceableState state)
            {
                var id = state.PlaceableId;
                SetDescriptionId(id);

                string name;
                string tag;
                Tier tier;
                int maxHealth;
                var description = SpacetimeService.conn.Db.PlaceableDesc.Id.Find(id);
                if (description != null)
                {
                    name = description.Name;
                    tag = description.Tag;
                    tier = description.Tier;
                    maxHealth = description.MaxHealth;
                }
                else
                {
                    name = null;
                    tag = null;
                    tier = default;
                    maxHealth = 0;
                }

                SetName(name);
                SetTag(tag);
                SetTier(tier);
                SetMaxHealth(maxHealth);
            }

            private void SetupHealth(HealthState state) => SetHealth(state != null ? Mathf.CeilToInt(state.Health) : null);
        }

        [RishValueType]
        public struct PlaceableTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct PlaceableTargetState
        {
            public int descriptionId;
            public RishString name;
            public Tier tier;
            public RishString tag;
            public int maxHealth;
            public int? health;
        }
    }
}