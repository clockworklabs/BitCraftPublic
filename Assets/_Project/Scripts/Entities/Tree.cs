using System.Collections;
using Cinemachine;
using UnityEngine;

public class Tree : AnimatedResource
{
    protected override IEnumerator DepleteAnimation()
    {
        Vector3 fallAxis = transform.position - _playerPosition;
        fallAxis.y = 0;

        var angle = 0f;
        while (angle < 85f)
        {
            angle = Vector3.Angle(_resourceModel.transform.up, Vector3.up);
            _resourceModel.transform.Rotate(fallAxis, (Mathf.Pow(angle, 1.3f) + 3f) * Time.deltaTime, Space.World);

            yield return null;
        }
    }
}