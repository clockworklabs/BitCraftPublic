using UnityEngine;

namespace BitCraft
{
    public class T_PointTool : MonoBehaviour
    {
        public T_ToolTypeCode ToolType;

        public bool IsActive => T_WorldControllerConnection.IsConnected &&
                                T_ToolManager.Instance.ToolIsSelected(ToolType);

    }
}