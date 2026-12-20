using UnityEngine;

namespace BitCraft.UI.Randy
{
    public readonly struct QuantityRange
    {
        public bool IsZero => min == 0 && max == 0;

        public readonly int min;
        public readonly int max;
        public readonly int stackSize;

        public QuantityRange(int min, int max)
        {
            this.min = Mathf.Max(0, min);
            this.max = Mathf.Max(min, max);
            stackSize = -1;
        }
        public QuantityRange(int min, int max, int stackSize)
        {
            this.min = Mathf.Max(0, min);
            this.max = Mathf.Max(min, max);
            this.stackSize = stackSize >= 0 ? Mathf.Max(this.max, stackSize) : -1;
        }

        private bool IsSingleNumber => max <= min;
        public bool IsStack => stackSize > 0;
        public string QuantityLabel => IsSingleNumber ? QuantityFormat.Format(min) : $"{{0}}-{{1}}|~{QuantityFormat.Format(min)}|~{QuantityFormat.Format(max)}";
        public string StackSizeLabel => QuantityFormat.Format(stackSize);
        public int Length => QuantityLabel.Length + (IsStack ? StackSizeLabel.Length + 1 : 0);

        public static implicit operator QuantityRange(int value) => new(value, value);

        public static QuantityRange operator *(QuantityRange a, QuantityRange b)
        {
            return new QuantityRange(a.min * b.min, a.max * b.max);
        }
    }
}