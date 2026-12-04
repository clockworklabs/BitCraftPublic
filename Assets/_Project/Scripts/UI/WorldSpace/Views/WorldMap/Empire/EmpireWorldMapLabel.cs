using RishUI;
using System;
using System.Collections.Generic;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace.Views.WorldMap
{
    public partial class EmpireWorldMapLabel : RishElement<EmpireWorldLabelProps, EmpireWorldLabelState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            CameraController.Instance.OnZoomed += OnCameraZoomed;
            Setup();
        }

        private void Setup()
        {
            OnCameraZoomed();
        }

        void IMountingListener.ElementWillUnmount()
        {
            CameraController.Instance.OnZoomed -= OnCameraZoomed;
        }

        protected override Element Render()
        {
            if (Props.useTextPaths)
            {
                // Debug.Log($"{Props.empireName}: Scale {State.scale}; Spacing {State.fontSpacingScale}; Path count: {Props.pathPoints.Count}");

                var children = new Children();

                foreach (var pt in Props.pathPoints)
                {
                    var tile = LargeHexTile
                               .FromOffsetCoordinates(pt.X, pt.Y,
                                   Dimensions.CurrentDimensionId)
                               .CenterTile;

                    children.Add(WorldSpaceElement.Create(
                        hexTile: tile,
                        showInMap: true,
                        offset: Props.offset,
                        depthDistance: null,
                        depthPower: null,
                        inScreen: new AnchoredElement
                        {
                            anchor = Anchor.Centered,
                            element = Content.Create(
                                empireEntityId: Props.empireEntityId,
                                empireName: pt.Character,
                                primaryColorId: Props.primaryColorId,
                                secondaryColorId: Props.secondaryColorId,
                                rotation: pt.Rotation,
                                textStrokeWidth: Props.textStrokeWidth,
                                fontSize: Props.fontSize,
                                scale: State.scale,
                                opacity: State.opacity)
                        }));
                }

                return Div.Create(children: children);
            }

            return WorldSpaceElement.Create(
                hexTile: Props.hexTile,
                showInMap: true,
                offset: Props.offset,
                depthDistance: null,
                depthPower: null,
                inScreen: new AnchoredElement
                {
                    anchor = Anchor.Centered,
                    element = Content.Create(
                        empireEntityId: Props.empireEntityId,
                        empireName: Props.empireName,
                        primaryColorId: Props.primaryColorId,
                        secondaryColorId: Props.secondaryColorId,
                        rotation: Props.rotation,
                        textStrokeWidth: Props.textStrokeWidth,
                        fontSize: Props.fontSize,
                        fontSpacing: Props.fontSpacing,
                        scale: State.scale,
                        opacity: State.opacity)
                });
        }

        private void OnCameraZoomed()
        {
            var mapZoom = CameraController.Instance.MapZoom;
            SetScale(GlobalWorldMapRenderer.Instance.GetEmpireLabelScale(mapZoom));
            SetOpacity(GlobalWorldMapRenderer.Instance.GetEmpireLabelOpacity(mapZoom));
        }
    }

    [RishValueType]
    public struct EmpireWorldLabelProps
    {
        public SmallHexTile hexTile;
        public Vector3 offset;
        public RishString empireName;
        public ulong empireEntityId;
        public int primaryColorId;
        public int secondaryColorId;
        public float rotation;

        public float textStrokeWidth;
        public float fontSize;
        public float fontSpacing;
        public RishList<EmpireWorldLabelPathPoint> pathPoints;
        public bool useTextPaths;
    }

    [RishValueType]
    public struct EmpireWorldLabelState
    {
        public float scale;
        public float opacity;
    }


}