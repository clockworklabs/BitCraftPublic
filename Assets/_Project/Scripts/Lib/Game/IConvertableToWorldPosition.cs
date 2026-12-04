using System;
using System.Linq;
using UnityEngine;

namespace BitCraft
{
    internal interface IConvertableToWorldPosition
    {
        Vector3 ToWorldPosition();
        Vector2 ToWorldPosition2();
    }
}