using UnityEngine;
using UnityEngine.EventSystems;

namespace HexGridUtil
{

    public class RightClickRecognizer
    {

        public delegate void Click(Vector3 mousePosition);
        public Click onRecognized;

        public void Handle()
        {
            if (Input.touchCount == 0 && Input.GetMouseButtonDown(1))
            {
                if (IsHoveringOnUI() == false)
                {
                    onRecognized(Input.mousePosition);
                }
            }
        }

        private bool IsHoveringOnUI()
        {
            if (EventSystem.current.currentSelectedGameObject == null)
            {
                return false;
            }
    
            bool isHoveringOnUI = EventSystem.current.currentSelectedGameObject.GetComponentInParent<Canvas>() != null;

            return isHoveringOnUI;
        }
    }
}