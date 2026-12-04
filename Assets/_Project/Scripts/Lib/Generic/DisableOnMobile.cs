using UnityEngine;

public class DisableOnMobile : MonoBehaviour
{
    public Behaviour[] behaviorsToDisable;
    public Collider[] collidersToDisable;
    public Cloth[] clothsToDisable;

    // Start is called before the first frame update
    private void Start()
    {
#if UNITY_IOS
        DisableComponents();
#endif
#if UNITY_ANDROID
        DisableComponents();
#endif
    }

    private void DisableComponents()
    {
        foreach (var component in behaviorsToDisable)
        {
            component.enabled = false;
        }

        foreach (var collider in collidersToDisable)
        {
            collider.enabled = false;
        }

        foreach (var cloth in clothsToDisable)
        {
            cloth.enabled = false;
        }
    }
}