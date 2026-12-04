using System;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class InputStackFilter : StaticDataFilter<InputStack>
    {
        protected override string[] Hints => new [] { "'Sti' will return Sticks." };
        
        public override bool IsMatch(InputStack obj, string searchTerm)
        {
            if (obj.type == ItemType.Cargo && obj.cargo != null)
            {
                return obj.cargo.DisplayName.Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase);
            }
            
            if (obj.type == ItemType.Item && obj.item != null)
            {
                return obj.item.DisplayName.Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase);
            }
            
            return false;
        }
    }
}