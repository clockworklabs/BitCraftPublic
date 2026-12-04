using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.Events;
using Roots;
using Roots.Utils;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Minimap
    {
        public partial class MinimapTexture : RishElement<MinimapTextureProps, MinimapTextureState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                MinimapRenderer.OnSnapshot.Add(Sappy.SetSnapshot);

                SetSnapshot(MinimapRenderer.Snapshot);
            }

            void IMountingListener.ElementWillUnmount()
            {
                MinimapRenderer.OnSnapshot.Remove(Sappy.SetSnapshot);
            }

            private static float _snapshotSizeMultiplier;
            private static float SnapshotSizeMultiplier
            {
                get
                {
                    if (_snapshotSizeMultiplier <= 0)
                    {
                        _snapshotSizeMultiplier = MinimapRenderer.Size / MinimapImage.WorldSize;
                    }

                    return _snapshotSizeMultiplier;
                }
            }

            protected override Element Render()
            {
                var snapshot = State.snapshot;

                var snapshotSize = Props.parentSize * SnapshotSizeMultiplier;
                var hSnapshotSize = snapshotSize * 0.5f;
                var snapshotCenter = snapshot.center + Props.offset;
                var m = Props.parentSize / MinimapImage.WorldSize;
                var snapshotLeft = snapshotCenter.x * m - hSnapshotSize;
                var snapshotBottom = snapshotCenter.y * m - hSnapshotSize;

                return Image.Create(
                    className: "position-absolute",
                    style: new Style
                    {
                        width = snapshotSize,
                        minWidth = snapshotSize,
                        maxWidth = snapshotSize,
                        height = snapshotSize,
                        minHeight = snapshotSize,
                        maxHeight = snapshotSize,
                        left = snapshotLeft,
                        bottom = snapshotBottom,
                    },
                    renderTexture: snapshot.texture);
            }

            [SapTarget]
            private void SetSnapshot(MinimapTextureData value) => RishSetSnapshot(value);
        }

        [RishValueType]
        public struct MinimapTextureProps
        {
            public float parentSize;
            public Vector2 offset;
        }

        [RishValueType]
        public struct MinimapTextureState
        {
            public MinimapTextureData snapshot;
        }
    }
}