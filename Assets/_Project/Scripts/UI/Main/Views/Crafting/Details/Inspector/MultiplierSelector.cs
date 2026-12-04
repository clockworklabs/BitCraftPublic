using System;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Details
        {
            public partial class Inspector
            {
                private partial class MultiplierSelector : RishElement<MultiplierSelectorProps>
                {
                    protected override Element Render()
                    {
                        var range = new Vector2Int(1, Mathf.Max(1, Props.maxMultiplier));

                        var value = Mathf.Clamp(Props.multiplier, range.x, range.y);

                        return NumericInput.Create(
                            value: value,
                            step: 1,
                            range: range,
                            showMax: true,
                            showSlider: true,
                            onChange: Sappy.OnAction);
                    }

                    [SapTarget]
                    private void OnAction(int v) => Props.onMultiplier?.Invoke(v);
                }

                [RishValueType]
                public struct MultiplierSelectorProps
                {
                    public int multiplier;
                    public int maxMultiplier;

                    public Action<int> onMultiplier;
                }
            }
        }
    }
}