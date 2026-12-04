using UnityEngine;

public class BuildLabel : MonoBehaviour
{
    [SerializeField]
    private BuildVersion _buildVersion;
    public BuildVersion Version => _buildVersion;
}