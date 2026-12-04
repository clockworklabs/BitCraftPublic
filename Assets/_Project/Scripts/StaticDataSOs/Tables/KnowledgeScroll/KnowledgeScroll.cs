using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class KnowledgeScroll : StaticDataScriptableObject<KnowledgeScrollDesc>
    {
        [StaticDataFilterable, Required]
        public Item item;

        [StaticDataFilterable, Required]
        public KnowledgeScrollType type;

        [StaticDataFilterable]
        public SecondaryKnowledge secondaryKnowledge;

        public bool knownByDefault;

        public bool autoCollect;

        [StaticDataFilterable]
        public string tag;

        public string title;

        [TextArea(5, 20)]
        public string content;

        public override string DisplayName => item != null ? item.DisplayName : "=== Null Item ===";
        protected override bool ShowIdInInspector => false;

        protected override KnowledgeScrollDesc ToSats()
        {
            return new KnowledgeScrollDesc
            {
                ItemId = item.id,
                ScrollType = type.id,
                SecondaryKnowledgeId = secondaryKnowledge != null ? secondaryKnowledge.id : 0,
                KnownByDefault = knownByDefault,
                AutoCollect = autoCollect,
                Title = title,
                Tag = tag,
                Content = content
            };
        }

        public override Action<List<KnowledgeScrollDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportKnowledgeScrollDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_knowledge_scroll_desc";
        }

        public override object GetPrimaryKey(KnowledgeScrollDesc sat)
        {
            return sat.ItemId;
        }

    }
}