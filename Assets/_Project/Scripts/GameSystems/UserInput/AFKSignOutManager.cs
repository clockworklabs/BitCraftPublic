using UnityEngine;
using BitCraft.Spacetime;

public class AFKSignOutManager : MonoBehaviour
{

    //private int _timeOut;
    //private long _nextCheck;
    //private bool _signedIn;
    //
    //private void SetNextCheck()
    //{
    //    _nextCheck = ServerTime.CurrentTime + _timeOut;
    //}
    //
    //private void Start()
    //{
    //    PlayerSignInHandler.SignedIn += OnPlayerSignedIn;
    //    PlayerSignOutHandler.SignedOut += OnPlayerSignedOut;
    //}
    //
    //private void OnDestroy()
    //{
    //    PlayerSignInHandler.SignedIn -= OnPlayerSignedIn;
    //    PlayerSignOutHandler.SignedOut -= OnPlayerSignedOut;
    //}
    //
    //void OnPlayerSignedIn()
    //{
    //    _signedIn = true;
    //    _timeOut = ParametersDescV2.Values.IdleDisconnectTimeoutSeconds * 1000;
    //    SetNextCheck();
    //}
    //
    //void OnPlayerSignedOut()
    //{
    //    _signedIn = false;
    //}
    //
    // private void Update()
    // {
    //     if (_signedIn)
    //     {
    //         if (Input.anyKey || Input.touchCount > 0 || Input.mouseScrollDelta != Vector2.zero)
    //         {
    //             SetNextCheck();
    //         }

    //         if (ServerTime.CurrentTime > _nextCheck)
    //         {
    //             Debug.Log("Signed out by AFKSignOutManager.");
    //             RequestManager.Shared.SignOut();
    //             SetNextCheck(); // in case OnPlayerSignedOut didn't complete
    //         }
    //     }
    // }
}