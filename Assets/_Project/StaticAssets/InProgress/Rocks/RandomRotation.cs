using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyLab
{
    public class RandomRotation : MonoBehaviour
    {
        public bool rotateX = true;
        public bool rotateY = true;
        public bool rotateZ = true;

        void Start()
        {
            Vector3 rotation = transform.rotation.eulerAngles;

            if (rotateX)
            {
                rotation.x = Random.Range(0f, 360f);
            }

            if (rotateY)
            {
                rotation.y = Random.Range(0f, 360f);
            }

            if (rotateZ)
            {
                rotation.z = Random.Range(0f, 360f);
            }

            transform.rotation = Quaternion.Euler(rotation);
        }
    }
}





