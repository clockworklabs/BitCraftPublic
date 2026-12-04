using System;
using UnityEngine;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class DevCommand : MonoBehaviour
{
    public event Action onChatClosed;

    private static DevCommand Instance { get; set; }

    void Awake()
    {
        Instance = this;
    }

    public static bool Execute(string commandString)
    {
        if (commandString == "/toggleVem")
        {
            var vem = MainSceneController.Shared.VisibleEntityManager;
            vem.gameObject.SetActive(!vem.gameObject.activeSelf);
            vem.ForceRefresh();
            Instance.onChatClosed?.Invoke();
            return true;
        }

        if (commandString.StartsWith("/hideRes "))
        {
            var resourceName = string.Join(" ", commandString.Split(' ').Skip(1));
            var resource = ResourceDesc.GetByName(resourceName);
            Debug.Log("Hiding " + resourceName);
            if (resource != null)
            {
                MainSceneController.Shared.VisibleEntityManager.AddHiddenResource(resource.Id);
            }

            Instance.onChatClosed?.Invoke();
            return true;
        }

        if (commandString.StartsWith("/showRes "))
        {
            var resourceName = string.Join(" ", commandString.Split(' ').Skip(1));
            var resource = ResourceDesc.GetByName(resourceName);
            Debug.Log("Showing" + resourceName);
            if (resource != null)
            {
                MainSceneController.Shared.VisibleEntityManager.RemoveHiddenResource(resource.Id);
            }

            Instance.onChatClosed?.Invoke();
            return true;
        }

        if (commandString == "/toggleMap")
        {
            var mapMeshBuilder = MainSceneController.Shared.MapMeshBuilder;
            mapMeshBuilder.gameObject.SetActive(!mapMeshBuilder.gameObject.activeSelf);
            Instance.onChatClosed?.Invoke();

            return true;
        }

        if (commandString.StartsWith("/Water"))
        {
            var onOffStr = commandString.Split(' ')[1];
            if (onOffStr == "on")
            {
                MainSceneController.Shared.HexTerrain.SetWaterEnabled(true);
            }
            if (onOffStr == "off")
            {
                MainSceneController.Shared.HexTerrain.SetWaterEnabled(false);
            }
            Instance.onChatClosed?.Invoke();

            return true;
        }

        if (commandString.StartsWith("/Terrain"))
        {
            var onOffStr = commandString.Split(' ')[1];
            if (onOffStr == "on")
            {
                MainSceneController.Shared.HexTerrain.SetTerrainEnabled(true);
            }
            if (onOffStr == "off")
            {
                MainSceneController.Shared.HexTerrain.SetTerrainEnabled(false);
            }
            Instance.onChatClosed?.Invoke();

            return true;
        }

        if (commandString == "/toggleCharacter")
        {
            Player.Local.gameObject.SetActive(!Player.Local.gameObject.activeSelf);
            Instance.onChatClosed?.Invoke();

            return true;
        }

        if (commandString == "/hideUI")
        {
            UIState.DeactivateUI();

            return true;
        }

        if (commandString == "/disconnect")
        {
            // DAB Note: Commented out
            //ServerManager.Disconnect();

            return true;
        }

        return false;
    }
}