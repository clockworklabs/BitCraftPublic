using System;
using UnityEngine;

namespace BitCraft
{
    public class T_ToolManager : MonoBehaviour
    {
        public static event Action<T_ToolTypeCode> OnToolChanged;

        public T_ToolTypeCode ToolType;

        public static T_ToolManager Instance;

        public void Awake()
        {
            Instance = this;
        }

        public void Start()
        {
            SetToolType(T_ToolTypeCode.NoiseArea);
        }

        public void SetToolType(T_ToolTypeCode toolTypeCode)
        {
            ToolType = toolTypeCode;
            OnToolChanged?.Invoke(toolTypeCode);
        }

        public bool ToolIsSelected(T_ToolTypeCode toolType)
        {
            return ToolType == toolType;
        }
    }
}