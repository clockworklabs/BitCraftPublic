using UnityEngine;

namespace BitCraft.VFX
{
    public class VFXBench_Entity : MonoBehaviour, IEntity
    {
        private static ulong _uniqueId = 1;

        public ulong EntityId
        {
            get
            {
                if (!_idSet)
                {
                    _entityId = _uniqueId++;
                    _idSet = true;
                }

                return _entityId;
            }
        }

        private ulong _entityId;
        private bool _idSet = false;
    }
}