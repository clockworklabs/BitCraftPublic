using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class ItemList : StaticDataScriptableObject<ItemListDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string listName;

        public string editorDisplayName;

        [ListDrawerSettings(ListElementLabelName = "@BitCraft.StaticData.ItemList.Possibility.GetListLabel($property)")]
        public List<Possibility> possibilities;


        public override string DisplayName => string.IsNullOrEmpty(editorDisplayName) ? listName : editorDisplayName;

        protected override ItemListDesc ToSats()
        {
            return new ItemListDesc()
            {
                Id = id,
                Name = listName,
                Possibilities = PossibilitiesToSats()
            };
        }

        public override Action<List<ItemListDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportItemListDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_item_list_desc";
        }

        public override object GetPrimaryKey(ItemListDesc sat)
        {
            return sat.Id;
        }

    }
}