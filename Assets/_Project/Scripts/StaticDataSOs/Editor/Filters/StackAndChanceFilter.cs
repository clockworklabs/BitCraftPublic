using System;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class StackAndChanceFilter : StaticDataFilter<StackAndChance>
    {
        protected override string[] Hints => new [] { "'Sti' will return Sticks." };
        
        public override bool IsMatch(StackAndChance obj, string searchTerm)
        {
            if (obj.stack.type == ItemType.Cargo && obj.stack.cargo != null)
            {
                return obj.stack.cargo.DisplayName.Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase);
            }
            
            if (obj.stack.type == ItemType.Item && obj.stack.item != null)
            {
                return obj.stack.item.DisplayName.Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase);
            }
            
            return false;
        }
    }
}