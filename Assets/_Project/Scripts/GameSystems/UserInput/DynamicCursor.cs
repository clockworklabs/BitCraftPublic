using UnityEngine;
using System.Collections.Generic;

public enum CursorType
{
    Normal = 0,
    HoldMove = 1,
    Hand,
    Building,
    Speech,
    Scythe,
    Axe,
    Sword,
    Pickaxe,
    Shovel,
    Knife,
    Fishing,
    Climb,
    Enter,
    InspectEntity
}

public class DynamicCursor : MonoBehaviour
{
    private static DynamicCursor _Instance { get; set; }

    [SerializeField]
    private List<Texture2D> _cursors;

    private static bool cursorsConfigureStart;
    private static bool cursorsConfigureFinished;
    private static readonly List<Texture2D> _runtimeCursors = new List<Texture2D>();

    private void Start()
    {
        if (!cursorsConfigureStart)
        {
            cursorsConfigureStart = true;
            ConfigureCursors();
        }

        _Instance = this;
        Reset();
    }

    private void ConfigureCursors()
    {
        if (Application.platform == RuntimePlatform.OSXPlayer ||
            Application.platform == RuntimePlatform.OSXEditor)
        {
            // We have to resize all cursors to 32x32
            TextureResizer.Resize(_cursors.ToArray(), 32, 32, newTextures =>
            {
                _runtimeCursors.AddRange(newTextures);
                cursorsConfigureFinished = true;
                if (lastCursor.HasValue)
                {
                    Set(lastCursor.Value);
                }

            });
        }
        else
        {
            // No other platforms are known to have issues with 64x64 cursors
            _runtimeCursors.AddRange(_cursors);
            cursorsConfigureFinished = true;
        }
    }

    private static CursorType? lastCursor;

    public static void Set(CursorType type)
    {
        if (cursorsConfigureFinished && _Instance._cursors.Count == _runtimeCursors.Count)
        {
            Cursor.SetCursor(_runtimeCursors[(int)type], Vector2.zero, CursorMode.Auto);
        }
        else
        {
            Cursor.SetCursor(_Instance._cursors[(int)type], Vector2.zero, CursorMode.Auto);
        }

        lastCursor = type;
    }

    public static void Reset()
    {
        Set(CursorType.Normal);
    }
}