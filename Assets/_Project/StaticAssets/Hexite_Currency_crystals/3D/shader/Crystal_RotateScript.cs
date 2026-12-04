using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BitCraft
{
    public class Crystal_RotateScript : MonoBehaviour
    {
        public float rotationSpeed = 10f;

        void Update()
        {

            float rotationY = rotationSpeed * Time.deltaTime;


            transform.Rotate(0, rotationY, 0);
        }
    }
}