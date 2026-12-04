using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class InteriorShape : StaticDataScriptableObject<InteriorShapeDesc>
    {
        [RenameAssetField, StaticDataFilterable]
        public string shapeName;

        [InlineButton(nameof(OpenInteriorToolScene), SdfIconType.Pencil, "Edit Footprint")]
        public Footprint footprint;

        public override string DisplayName => shapeName;

        protected override InteriorShapeDesc ToSats()
        {
            return GetAdjustedDesc();
        }

        public override Action<List<InteriorShapeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportInteriorShapeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_interior_shape_desc";
        }

        // This post-processing on InteriorShape used to happen on the server, and has been replicated here.
        // I have preserved the comments from the server for each adjustment.
        private InteriorShapeDesc GetAdjustedDesc()
        {
            // When reading the csv, the server converted to offset coords.
            var copy = new Footprint { tiles = footprint.tiles.Clone() };
            for (var i = 0; i < copy.tiles.Count; i++)
            {
                var t = copy.tiles[i];
                var offsetCoords = new HexCoordinates(t.x, t.z, 0).ToOffsetCoordinates();
                copy.tiles[i] = new Footprint.Tile { x = offsetCoords.X, z = offsetCoords.Z, type = t.type };
            }
            var bounds = copy.GetBounds();

            //Offset everything because (0,0) can be weird
            bounds.xMin -= 1;
            bounds.zMin -= 1;

            var footprintSats = copy.ToSats();
            foreach (var fp in footprintSats)
            {
                if ((bounds.zMin % 2 != 0 && fp.Z > 0) || (bounds.zMin % 2 == 0 && fp.Z < 0))
                {
                    //Offsetting HexCoordinates is weird
                    fp.X += fp.Z % 2;
                }
            }

            return new InteriorShapeDesc
            {
                Id = id,
                Footprint = footprintSats,
                MinX = bounds.xMin,
                MinZ = bounds.zMin,
                SizeX = bounds.xMax - bounds.xMin,
                SizeZ = bounds.zMax - bounds.zMin
            };
        }

        private void OpenInteriorToolScene()
        {
#if UNITY_EDITOR
            Debug.Log($"OpenInteriorToolScene for {this.DisplayName} : {this.id}");

            InteriorDataTool.SetEditorRecentHistory(InteriorToolTypes.InteriorShape, this.id);

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Assets/_Project/Tools/HexGridUtil/Scenes/InteriorTool.unity");
            }
            else
            {
                StaticDataHelper.RequestRunScene("Assets/_Project/Tools/HexGridUtil/Scenes/InteriorTool.unity");
            }
#endif
        }

        public override object GetPrimaryKey(InteriorShapeDesc sat)
        {
            return sat.Id;
        }

    }
}



