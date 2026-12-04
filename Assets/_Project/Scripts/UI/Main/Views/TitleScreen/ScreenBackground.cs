using System;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class ScreenBackground : RishElement<ScreenBackgroundProps, ScreenBackgroundState>, IMountingListener
        {
            private static string _sessionSpriteAddress;

            void IMountingListener.ElementDidMount()
            {
                Config.OnActiveServerChanged += OnActiveServerChanged;
            }

            void IMountingListener.ElementWillUnmount()
            {
                Config.OnActiveServerChanged -= OnActiveServerChanged;
            }

            protected override Element Render() => Image.Create(
                attributes: Props.attributes,
                spriteAddress: State.spriteAddress,
                scaleMode: ScaleMode.ScaleAndCrop,
                children: Props.children);

            private void OnActiveServerChanged() => SetSpriteAddress(SelectSpriteAddress());

            internal static string SelectSpriteAddress()
            {
                if (string.Equals(Config.ActiveServer.Name, "Early Access", StringComparison.Ordinal))
                {
                    return "UI/title-background-art";
                }

                return _sessionSpriteAddress ??= $"UI/title-screen-background-{UnityEngine.Random.Range(1, 9):00}";
            }
        }

        [RishValueType]
        public struct ScreenBackgroundProps
        {
            [Expand]
            public VisualAttributes attributes;

            public Children children;
        }

        [RishValueType]
        public struct ScreenBackgroundState
        {
            public RishString spriteAddress;

            [Default]
            private static ScreenBackgroundState Default => new()
            {
                spriteAddress = ScreenBackground.SelectSpriteAddress()
            };
        }
    }
}