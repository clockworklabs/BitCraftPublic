using UnityEngine;

// This class provides singleton access to a GameObject in the scene
// that can be used to get access to StartCoroutine/StopCoroutine etc.
class SharedGameObject : MonoBehaviour
{
    private SharedGameObject() { }

    private static SharedGameObject _instance;

    void Awake()
    {
        _instance = this;
    }

    public static SharedGameObject Instance => _instance;
}