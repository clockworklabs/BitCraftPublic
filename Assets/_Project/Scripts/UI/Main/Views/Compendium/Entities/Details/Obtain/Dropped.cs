using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class Dropped : RishElement<DroppedProps, DroppedState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => !State.isHidden
                ? EntityDetailPanel.Create(
                    title: "Dropped by",
                    children: Grid.Create(
                            gap: 1,
                            alignment: Grid.Alignment.Left,
                            children: State.creatures))
                : Element.Null;

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var isHidden = true;
                    var creatures = new Children();

                    foreach (var enemyDesc in EnemyDesc.Enumerator)
                    {
                        if (!enemyDesc.GetCompendiumDrops().Any(drop => drop.id == Props.entityId &&
                            Props.entityType.IsEqualTo(drop.type))) continue;

                        isHidden = false;

                        creatures.Add(EntityConcept.Create(
                            type: EntityType.Creature,
                            id: (int)enemyDesc.EnemyType,
                            clickAction: OnEntityClicked));
                    }

                    SetIsHidden(isHidden);
                    SetCreatures(creatures);
                }
            }

            private void OnEntityClicked(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct DroppedProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct DroppedState
        {
            public bool isHidden;
            public Children creatures;
        }
    }
}