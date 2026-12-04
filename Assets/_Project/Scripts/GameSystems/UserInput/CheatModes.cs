using BitCraft.UI.Randy;
using BitCraft;

public static class CheatModes
{
#if !BITCRAFT_PRODUCTION
    public static bool IsGameMaster { get; set; } = false;
    public static FloatHexTile? TargetFloat;
    public static ulong? ActorEntityId;

    public static bool MoveBuilding
    {
        get
        {
            return moveBuilding;
        }
        set
        {
            UnityEngine.Debug.Log($"[Cheat] CheatModes.MoveBuilding: Setting value {moveBuilding} -> {value}");
            moveBuilding = value;
        }
    }

    private static bool moveBuilding;

    public static bool PlaceBuilding
    {
        get
        {
            return placeBuilding;
        }
        set
        {
            UnityEngine.Debug.Log($"[Cheat] CheatModes.PlaceBuilding: Setting value {placeBuilding} -> {value}");
            placeBuilding = value;
        }
    }

    private static bool placeBuilding;

    public static bool PlaceFromCompendium
    {
        get
        {
            return placeFromCompendium;
        }
        set
        {
            UnityEngine.Debug.Log($"[Cheat] CheatModes.PlaceFromCompendium: Setting value {placeFromCompendium} -> {value}");
            placeFromCompendium = value;
        }
    }

    private static bool placeFromCompendium;

    public static void Init()
    {
        PopupEvents.OnPopupClose += OnPopupClose;
    }

    private static void OnPopupClose(PopupType type)
    {
        // Note: might be better to use one of these ...
        // ExitConstructionMode -> UIState.Close -> PopupEvents.OnPopupClose
        // CancelConstruction
        // bool InConstructionMode
        if (type == PopupType.ConstructionMenu)
        {
            if (PlaceBuilding)
            {
                PlaceBuilding = false;
            }

            if (MoveBuilding)
            {
                MoveBuilding = false;
            }
        }

        if (type == PopupType.CompendiumWindow)
        {
            if (PlaceFromCompendium)
            {
                PlaceFromCompendium = false;
                TargetFloat = null;
            }
        }
    }
#endif
}