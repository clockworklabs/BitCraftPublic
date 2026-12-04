using System;

namespace BitCraft.VFX
{
    [Serializable]
    public struct VfxReference
    {
        public string key;

        public bool IsValid => !string.IsNullOrEmpty(key);
    }
}