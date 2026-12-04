using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Minimap : RishElement<NoProps, MinimapState>, IMountingListener
    {
        private SapStem<bool> OnShowTrackersStem { get; } = new();
        public SapTargets<bool> OnShowTrackers => OnShowTrackersStem.Targets;
        private SapStem<int> OnRotationStem { get; } = new();
        public SapTargets<int> OnRotation => OnRotationStem.Targets;

        public bool CurrentShowTrackers => State.showTrackers;
        public int CurrentRotation => State.rotation;

        void IMountingListener.ElementDidMount()
        {
            CameraController.Instance.OnMap += SetInMap;
            Dimensions.OnAfterDimensionChanged += OnDimensionChange;
            MinimapRotation.OnRotate.Add(Sappy.SetRotation);
        }

        void IMountingListener.ElementWillUnmount()
        {
            CameraController.Instance.OnMap -= SetInMap;
            Dimensions.OnAfterDimensionChanged -= OnDimensionChange;
            MinimapRotation.OnRotate.Remove(Sappy.SetRotation);
        }

        protected override Element Render()
        {
            var hidden = State.hidden;
            var rotation = State.rotation;

            return Div.Create(
                className: new ClassName
                {
                    "minimap",
                    "position-absolute",
                    "m-3",
                    "right-0"
                },
                style: new Style { rotate = -rotation },
                children: new Children
                {
                    hidden
                        ? Element.Null
                        : Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "m-5",
                                "rounded-circle",
                                "overflow-hidden"
                            },
                            style: new Style
                            {
                                backgroundColor = CameraController.Instance.Camera.backgroundColor
                            },
                            children: MinimapImage.Create()),
                    Image.Create(
                        key: 1,
                        className: "absolute-fill",
                        spriteAddress: hidden
                            ? "UI/map-compass-background"
                            : "UI/map-minimap-background",
                        children: Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "pointer-none",
                                "m-5"
                            },
                            style: new Style { rotate = rotation },
                            children: MinimapContext.Create())),
                    Image.Create(
                        key: 2,
                        className: new ClassName
                        {
                            "absolute-fill",
                            "mt-n1"
                        },
                        spriteAddress: hidden
                            ? "UI/map-compass-arrow"
                            : "UI/map-minimap-compass")
                });
        }

        private void OnDimensionChange(DimensionDescriptionState sourceDimension, DimensionDescriptionState targetDimension) => SetInInterior(Dimensions.ShouldHideMap());

        [SapTarget]
        private void SetRotation(float v)
        {
            var value = Mathf.RoundToInt(v);
            SetRotation(value);

            OnRotationStem.Send(value);
        }

        private void SetInMap(bool v)
        {
            RishSetInMap(v);

            OnShowTrackersStem.Send(State.showTrackers);
        }

        private void SetInInterior(bool v)
        {
            RishSetInInterior(v);

            OnShowTrackersStem.Send(State.showTrackers);
        }
    }

    [RishValueType]
    public struct MinimapState
    {
        public bool inMap;
        public bool inInterior;
        public int rotation;

        [Default]
        private static MinimapState Default => new() { inMap = CameraController.Instance.ShowingMap, inInterior = Dimensions.ShouldHideMap() };

        public bool hidden => inMap || inInterior;
        public bool showTrackers => !hidden;
    }
}