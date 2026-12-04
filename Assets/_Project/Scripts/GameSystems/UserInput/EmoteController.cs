using BitCraft.Spacetime;
using UnityEngine;

public class EmoteController
{
    private EmoteController _instance;

    private static long _lastEmoteTime;

    private static System.Action<int> _onEmote;

    private static void OnEmote(int emoteId) => _onEmote?.Invoke(emoteId);

    public static void Init(System.Action<int> onEmote)
    {
        GameInputManager.Shared.Register(HandleInput, -10);
        _onEmote = onEmote;
    }

    private const long WaitTimeBeforeAllowNewEmote = 1000; //millis

    private static bool HandleInput()
    {
        if (ServerTime.CurrentTime - _lastEmoteTime < WaitTimeBeforeAllowNewEmote)
        {
            return false;
        }

        if (Input.GetKey(KeyCode.LeftShift))
        {
            foreach (var emoteDescription in EmoteDesc.Enumerator)
            {
                if (string.IsNullOrEmpty(emoteDescription.KeyCode))
                {
                    continue;
                }

                if (Input.GetKeyDown(emoteDescription.KeyCode.ToLower()))
                {
                    _lastEmoteTime = ServerTime.CurrentTime;
                    OnEmote(emoteDescription.Id);
                    return true;
                }
            }
        }
        return false;
    }
}