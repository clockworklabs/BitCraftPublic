using System;
using System.Collections.Generic;
using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

namespace HexGridUtil
{
    public class InteriorToolPreviewModel : MonoBehaviour
    {
        public Transform ModelPreview;
        public Transform FootprintPreview;
        public List<InteriorToolPreviewModel> Children = new();
        public InteriorToolScenePreviewManager.InstanceTypeCode InstanceType;
        [NonSerialized] public Action<HexDirection> ApplyClumpRotation;
        [NonSerialized] public HexDirection CurrentDirection;
        [NonSerialized] public bool IsClumpPlacement;
    }
}