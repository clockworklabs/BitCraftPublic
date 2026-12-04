using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab SliderTab => new Tab { title = "Slider", modalContent = SliderPlayground.Create() };

        public partial class SliderPlayground : RishElement<NoProps, SliderPlaygroundState>
        {
            protected override Element Render() => VStack.Create(gap: 4, children: new Children
            {
                HStack.Create(className: "align-items-center", gap: 1, children: new Children {
                    Div.Create(className: "flex-grow-1", children: Slider.Create(value: State.v0, action: SetV0)),
                    Div.Create(className: new ClassName { "text-right", "themed", "text-azure" }, style: new Style { width = 100 }, children: P.Create(text: $"{State.v0:F}"))
                }),
                HStack.Create(className: "align-items-center", gap: 1, children: new Children {
                    Div.Create(className: "flex-grow-1", children: Slider.Create(value: State.v1, range: SliderPlaygroundState.Range1, action: SetV1)),
                    Div.Create(className: new ClassName { "text-right", "themed", "text-azure" }, style: new Style { width = 100 }, children: P.Create(text: $"{State.v1:F}"))
                }),
                HStack.Create(className: "align-items-center", gap: 1, children: new Children {
                    Div.Create(className: "flex-grow-1", children: Slider.Create(value: State.v2, range: SliderPlaygroundState.Range2, isInteger: true, action: SetV2)),
                    Div.Create(className: new ClassName { "text-right", "themed", "text-azure" }, style: new Style { width = 100 }, children: P.Create(text: $"{State.v2}"))
                })
            });
        }

        [RishValueType]
        public struct SliderPlaygroundState
        {
            public static readonly Vector2 Range1 = new(2, 7);
            public static readonly Vector2Int Range2 = new(-3, 5);

            public float v0;
            public float v1;
            public float v2;

            [Default]
            private static SliderPlaygroundState Default => new()
            {
                v0 = Random.value,
                v1 = Random.Range(Range1.x, Range1.y),
                v2 = Random.Range(Range2.x, Range2.y),
            };
        }
    }
}