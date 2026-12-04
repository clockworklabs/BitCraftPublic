using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RandomObjectDisabler : MonoBehaviour
{
    public GameObject[] objectsToDisable; // Array of public objects to disable
    public int minDisabledObjects = 1; // Minimum number of objects to disable
    public int maxDisabledObjects = 3; // Maximum number of objects to disable

    private void Start()
    {
        if (transform == null) { return; } //Safeguard

        if (objectsToDisable == null)
        {
            return;
        }

        if (objectsToDisable.Any(o => o == null))
        {
            Log.Warning($"RandomObjectDisabler on {transform.GetFullScenePath()} has null objects. Not running this logic.");
            return;
        }

        // Calculate the random number of objects to disable based on the object's world position
        int numObjectsToDisable = Random.Range(minDisabledObjects, maxDisabledObjects + 1);
        float posX = transform.position.x;
        float posY = transform.position.y;
        float posZ = transform.position.z;
        int seed = Mathf.RoundToInt(posX * posY * posZ); // Use the product of the position values as a seed for Random
        Random.InitState(seed); // Set the Random seed

        // Disable a random number of objects from the array
        int numObjectsDisabled = 0;
        while (numObjectsDisabled < numObjectsToDisable && numObjectsDisabled < objectsToDisable.Length)
        {
            int randomIndex = Random.Range(0, objectsToDisable.Length);
            if (objectsToDisable[randomIndex].activeSelf)
            {
                objectsToDisable[randomIndex].SetActive(false);
                numObjectsDisabled++;
            }
        }
    }
}