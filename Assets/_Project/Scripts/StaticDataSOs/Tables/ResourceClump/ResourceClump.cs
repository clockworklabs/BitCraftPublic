using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using SpacetimeDB.BSATN;
using UnityEngine;

namespace BitCraft.StaticData
{
    public partial class ResourceClump : StaticDataScriptableObject<ResourceClumpDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string clumpName;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel"), Required]
        [InlineButton(nameof(OpenInteriorToolScene), SdfIconType.Pencil, "Edit Footprint")]
        public List<Placement> placements;

        public override string DisplayName => clumpName;

        protected override ResourceClumpDesc ToSats()
        {
            return new ResourceClumpDesc
            {
                Id = id,
                ResourceId = placements.Select(p => p.resource.id).ToList(),
                X = placements.Select(p => p.xz.x).ToList(),
                Z = placements.Select(p => p.xz.z).ToList(),
                Direction = placements.Select(p => p.direction).ToList()
            };
        }

        public override Action<List<ResourceClumpDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportResourceClumpDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_resource_clump_desc";
        }

        // Needed because Placement is struct and not class
        public void ReplacePlacement(Placement model, Placement newModel)
        {
            int index = placements.IndexOf(model);
            placements[index] = newModel;
        }

        private void OpenInteriorToolScene()
        {
#if UNITY_EDITOR
            Debug.Log($"OpenInteriorToolScene for {this.DisplayName} : {this.id}");

            InteriorDataTool.SetEditorRecentHistory(InteriorToolTypes.ResourceClump, this.id);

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

        public override object GetPrimaryKey(ResourceClumpDesc sat)
        {
            return sat.Id;
        }

    }
}



