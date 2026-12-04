using UnityEngine;

namespace HexGridUtil
{
    public class EndCircle : MonoBehaviour
    {
        [SerializeField]
        private GameObject _circleA;

        void Update()
        {
            if (!Mathf.Approximately(transform.localScale.magnitude, _circleA.transform.localScale.magnitude))
            {
                transform.localScale = _circleA.transform.localScale;
            }
        }

    }

}