using UnityEngine;

public class PrefabRandomizer : MonoBehaviour
{
    public GameObject[] objectPrefabs;    // Array of object prefabs
    public float[] objectWeights;         // Array of corresponding object weights

    private void Start()
    {
        // Set seed based on world position
        int seed = Mathf.FloorToInt(transform.position.x + transform.position.y + transform.position.z);

        // Initialize random number generator with seed
        Random.InitState(seed);

        // Select object based on weights
        GameObject selectedObject = ChooseRandomObject();

        // Spawn the selected object as a child of this object
        Instantiate(selectedObject, transform.position, Quaternion.identity, transform);
    }

    private GameObject ChooseRandomObject()
    {
        // Calculate total weight
        float totalWeight = 0f;
        foreach (float weight in objectWeights)
        {
            totalWeight += weight;
        }

        // Generate a random number within total weight range
        float randomValue = Random.Range(0f, totalWeight);

        // Iterate through objects and select one based on weighted probability
        float weightSum = 0f;
        for (int i = 0; i < objectPrefabs.Length; i++)
        {
            weightSum += objectWeights[i];
            if (randomValue <= weightSum)
            {
                return objectPrefabs[i];
            }
        }

        // This should never happen, but return null just in case
        return null;
    }
}