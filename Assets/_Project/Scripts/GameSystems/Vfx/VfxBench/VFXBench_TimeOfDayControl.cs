using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing.Printing;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    [SelectionBase]
    public class VFXBench_TimeOfDayControl : MonoBehaviour
    {
        [Serializable]
        public struct TimeSetting
        {
            public GameObject Obj;
        }
        
        public TimeSetting day;
        public TimeSetting night;

        [Button(icon: SdfIconType.Sun), HorizontalGroup]
        public void Day()
        {
            Apply(day);
        }
        
        [Button(icon: SdfIconType.Moon), HorizontalGroup]
        public void Night()
        {
            Apply(night);
        }

        private void Apply(TimeSetting setting)
        {
            DisableAll();
            setting.Obj.SetActive(true);
            
        }

        private void DisableAll()
        {
            day.Obj.SetActive(false);
            night.Obj.SetActive(false);
        }
    }
}
