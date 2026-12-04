using RishUI;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class EntityBuffsAndDebuffs : RishElement<EntityBuffsAndDebuffsProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            for (var i = 0; i < Props.buffsAndDebuffs.Count; i++)
            {
                var id = Props.buffsAndDebuffs[i];
                var durationOverride = Props.buffDurationOverrides[i];

                if (!BuffDesc.TryGet(id, out var desc) || desc.Stats.Count <= 0)
                {
                    continue;
                }

                var stats = new RishList<EntityStat>();

                foreach (var stat in desc.Stats)
                {
                    stats.Add(EntityStat.FromCsvStatEntry(stat));
                }

                children.Add(VStack.Create(
                                 gap: 1,
                                 children: new Children
                                 {
                                     HStack.Create(
                                         className: new ClassName
                                         {
                                             "align-items-center",
                                             "justify-content-between"
                                         },
                                         children: new Children
                                         {
                                             BuffDebuffLabel.Create(id: id),
                                             P.Create(text: TimeFormat.Short(durationOverride != 0 ? durationOverride : desc.Duration)),
                                         }),
                                     stats.Count > 0
                                         ? Roots.Div.Create(
                                             style: new Style { marginLeft = 68 },
                                             children: EntityStats.Create(stats: stats))
                                         : Element.Null
                                 }));
            }

            return VStack.Create(gap: 1, children: children);
        }
    }

    [RishValueType]
    public struct EntityBuffsAndDebuffsProps
    {
        public RishList<int> buffsAndDebuffs;
        public RishList<int> buffDurationOverrides;
    }
}