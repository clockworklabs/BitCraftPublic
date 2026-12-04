using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class QuestDrop : StaticDataScriptableObject<QuestDropDesc>
    {
        public enum Type
        {
            Extraction,
            EnemyDrop,
            ItemList
        }

        [Required, StaticDataFilterable]
        public QuestChain questChain;

        [InfoBox("Optional stage. Leave blank if you want this item to drop regardless of the specific stage.")]
        public QuestStage stage;

        [StaticDataFilterable]
        public Type type;

        [ShowIf(nameof(type), Type.Extraction)]
        public Extraction extraction;

        [ShowIf(nameof(type), Type.EnemyDrop)]
        public Enemy enemy;

        [ShowIf(nameof(type), Type.ItemList)]
        public ItemList itemList;

        [StaticDataFilterable]
        public StackAndChance itemDrop;

        public override string DisplayName
        {
            get
            {
                var sourceName = type switch
                {
                    Type.Extraction => extraction != null ? extraction.DisplayName : "NullExtraction",
                    Type.EnemyDrop => enemy != null ? enemy.DisplayName : "NullEnemy",
                    Type.ItemList => itemList != null ? itemList.DisplayName : "NullLootTable",
                    _ => throw new ArgumentOutOfRangeException()
                };

                return $"{itemDrop.stack.NameNoQuantity()}_{sourceName}";
            }
        }

        protected override QuestDropDesc ToSats()
        {
            return new QuestDropDesc
            {
                Id = id,
                ExtractionId = type == Type.Extraction ? extraction.id : 0,
                EnemyId = type == Type.EnemyDrop ? (int)enemy.type : 0,
                ItemListId = type == Type.ItemList ? itemList.id : 0,
                RequiredQuestId = questChain.id,
                RequiredStageId = stage != null ? stage.id : 0,
                ItemDrop = itemDrop.ToSats()
            };
        }

        public override object GetPrimaryKey(QuestDropDesc sat)
        {
            return sat.Id;
        }

        public override Action<List<QuestDropDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportQuestDropDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_quest_drop_desc";
        }
    }
}