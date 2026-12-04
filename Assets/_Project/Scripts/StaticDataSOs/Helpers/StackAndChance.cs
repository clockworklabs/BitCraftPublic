using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    [Serializable]
    public struct StackAndChance
    {
        public float chance;
        
        [HideLabel, InlineProperty(LabelWidth = 0)]
        public Stack stack;
        
        public string GetListLabel()
        {
            return $"[{chance * 100:0.0}%] {stack}";
        }
        
        public ProbabilisticItemStack ToSats()
        {
            return new ProbabilisticItemStack
            {
                ItemStack = stack.ToSats(),
                Probability = chance
            };
        }
    }
}