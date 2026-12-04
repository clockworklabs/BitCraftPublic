using UnityEngine;

namespace HexGridUtil
{
    public class MouseMovementRecognizer
    {
        public delegate void Movement(Vector3 mousePosition);
        public Movement onRecognized;

        public void Handle()
        {
            if (Input.touchCount == 0)
            {
                onRecognized(Input.mousePosition);
            }
        }
    }
}