using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    public class T_LoadingPanel : T_Panel
    {
        public static T_LoadingPanel Instance { get; private set; }

        public override void Awake()
        {
            base.Awake();
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}