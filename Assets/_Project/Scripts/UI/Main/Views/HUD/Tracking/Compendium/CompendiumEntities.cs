using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class CompendiumEntities : RishElement, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                CompendiumTrackingState.OnChanged += Sappy.MakeDirty;
            }

            void IMountingListener.ElementWillUnmount()
            {
                CompendiumTrackingState.OnChanged -= Sappy.MakeDirty;
            }

            protected override Element Render()
            {
                var children = new Children();
                foreach (var entity in CompendiumTrackingState.GetTrackedEntities())
                {
                    children.Add(CompendiumEntity.Create(
                                     key: Key(entity.EntityType, entity.DescriptionId),
                                     entityType: entity.EntityType,
                                     descriptionId: entity.DescriptionId));
                }

                return VStack.Create(gap: 1, children: children);
            }

            [SapTarget]
            private void MakeDirty() => Dirty();

            private static ulong Key(Spacetime.EntityType entityType, int descriptionId) => ((ulong)entityType << 32) | (uint)descriptionId;
        }
    }
}