using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroyAfter : MonoBehaviour
{
    public float destroyTime = 1.0f;

    private float _startTime;

    private void Awake()
    {
        _startTime = Time.time;
    }

    private void Update()
    {
        if (Time.time - _startTime > destroyTime)
        {
            Destroy(gameObject);
        }
    }
}