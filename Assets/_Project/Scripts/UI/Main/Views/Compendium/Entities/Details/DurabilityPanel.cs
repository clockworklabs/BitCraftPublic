using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddDurabilityPanels()
            {
                foreach (var item in ItemDesc.Enumerator.Where(item => item.ConvertToOnDurabilityZero > 0))
                {
                    yield return null;
                    Add("Breaks into", One(Item(item.Id)), One(Item(item.ConvertToOnDurabilityZero)), order: 80);
                }
            }
        }
    }
}