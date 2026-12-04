using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ProgressBarTab => new Tab { title = "Siege Bar", modalContent = ProgressBarPlayground.Create(), hudContent = ProgressBarPlayground.Create(context: UIContext.HUD) };

        public partial class ProgressBarPlayground : RishElement<ProgressBarPlaygroundProps, ProgressBarPlaygroundState>
        {
            protected override Element Render() => VStack.Create(
                gap: 4,
                children: new Children
                {
                    EffortProgressBar.Create(
                        context: Props.context,
                        color: ProgressBar.Color.Green,
                        value: 200,
                        total: 800),
                    EffortProgressBar.Create(
                        context: Props.context,
                        color: ProgressBar.Color.Blue,
                        value: 100,
                        total: 150,
                        invertedFill: true),
                    EffortProgressBar.Create(
                        context: Props.context,
                        color: ProgressBar.Color.Yellow,
                        value: 1,
                        total: 10),
                    EffortProgressBar.Create(
                        context: Props.context,
                        color: ProgressBar.Color.Red,
                        value: 675,
                        total: 1000),
                    EffortProgressBar.Create(
                        context: Props.context,
                        color: ProgressBar.Color.Red,
                        value: 675,
                        total: 1000,
                        steps: 11),
                    Div.Create(
                        className: "flex-row",
                        style: new Style
                        {
                            height = 350
                        },
                        children: ProgressBar.Create(
                            context: Props.context,
                            vertical: true,
                            value: 0.35f,
                            steps: 3))
                });
        }

        [RishValueType]
        public struct ProgressBarPlaygroundProps
        {
            public UIContext context;
        }

        [RishValueType]
        public struct ProgressBarPlaygroundState
        {
            private static readonly Vector2 Range1 = new(2, 7);
            private static readonly Vector2Int Range2 = new(-3, 5);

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