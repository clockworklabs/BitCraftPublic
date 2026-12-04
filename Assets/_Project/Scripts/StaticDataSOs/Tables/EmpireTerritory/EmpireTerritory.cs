using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class EmpireTerritory : MultiStaticDataScriptableObject<EmpireTerritoryDesc>
    {
        [Serializable]
        public struct Entry
        {
            public ushort empireChunks;
            public byte rank1;
            public byte rank2;
            public byte rank3;
            public byte rank4;
            public byte rank5;
            public byte rank6;
            public byte rank7;
            public byte rank8;
            public Collectible crown;
        }

        public override string DisplayName => "Table";
        protected override bool ShowIdInInspector => false;

        [TableList(AlwaysExpanded = true)]
        public List<Entry> entries;

        public override IEnumerable<EmpireTerritoryDesc> AllToSats()
        {
            return entries.Select((e, index) => new EmpireTerritoryDesc
            {
                Id = (byte)(index + 1),
                Chunks = e.empireChunks,
                Ranks = new List<byte> { e.rank1, e.rank2, e.rank3, e.rank4, e.rank5, e.rank6, e.rank7, e.rank8 },
                CrownCollectibleId = e.crown?.id ?? 0
            }).ToList();
        }

        public override Action<List<EmpireTerritoryDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEmpireTerritoryDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_empire_territory_desc";
        }

        public override object GetPrimaryKey(EmpireTerritoryDesc sat)
        {
            return sat.Id;
        }

    }
}


