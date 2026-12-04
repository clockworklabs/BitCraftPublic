using lisandroct.Core.Utils;
using UnityEngine;

public class RandomizeResourceScale : MonoBehaviour
{
    [MinMax(0.1f, 2f, 1f, 1f)]
    public Vector2 heightRange = new Vector2(0.8f, 1.2f);
    [MinMax(0.1f, 2f, 1f, 1f)]
    public Vector2 widthRange = new Vector2(0.9f, 1.1f);

    public void ApplyRandom(Vector3 seedPosition, LightweightTransform target)
    {
        var hash = HexMetrics.SampleHashGrid(seedPosition * 4);
        var rolledHeight = Mathf.Lerp(heightRange.x, heightRange.y, hash);
        var rolledWidth = Mathf.Lerp(widthRange.x, widthRange.y, hash);
        target.localScale = Vector3.Scale(target.localScale,
                                          new Vector3(rolledWidth, rolledHeight, rolledWidth));
    }
}