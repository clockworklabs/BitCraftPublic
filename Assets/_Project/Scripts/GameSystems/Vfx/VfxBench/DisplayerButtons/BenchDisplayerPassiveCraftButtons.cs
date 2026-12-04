using BitCraft.VFX;
using BitCraft.VFX.Emitters;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    public partial class VFXBench_Displayer : MonoBehaviour
    {
#if UNITY_EDITOR
        private bool _checkedPassiveCraft;
        private OnPassiveCraft _passiveCraftVfx;

        [Button, ShowIf(nameof(IsPassiveCraftBuilding)), HorizontalGroup("PassiveCraft")]
        private void PassiveCraftOn()
        {
            _passiveCraftVfx.DebugTurnOn();
        }
        
        [Button, ShowIf(nameof(IsPassiveCraftBuilding)), HorizontalGroup("PassiveCraft")]
        private void PassiveCraftOff()
        {
            _passiveCraftVfx.DebugTurnOff();
        }

        private bool IsPassiveCraftBuilding()
        {
            if (_checkedPassiveCraft)
            {
                return _passiveCraftVfx != null;
            }
            
            _checkedPassiveCraft = true;
            
            var vfxs = resourceRoot.GetComponentsInChildren<VFXSource>();
            foreach (var vfxSource in vfxs)
            {
                if (vfxSource.behaviour is OnPassiveCraft passiveCraft)
                {
                    _passiveCraftVfx = passiveCraft;
                    return true;
                }
            }

            return false;
        }
#endif
    }
}