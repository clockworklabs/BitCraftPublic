using System.Collections;
using UnityEngine;
using BitCraft.Spacetime;

public class TravelerRuins : MonoBehaviour
{
    [SerializeField]
    private GameObject _spawnVfx;

    //    Coroutine _spawnVfxCoroutine;

    public void SetCamp(NpcType type, bool spawnVfx)
    {
        if (spawnVfx)
        {
            SpawnVfx();
        }
    }

    public void LeaveCamp()
    {
        SpawnVfx();
    }

    private void SpawnVfx()
    {
        _spawnVfx.SetActive(false);
        _spawnVfx.SetActive(true);
        /*
                if (_spawnVfxCoroutine != null)
                {
                    StopCoroutine(_spawnVfxCoroutine);
                }
                _spawnVfxCoroutine = StartCoroutine(HideVFX());
        */
    }

    /*
    IEnumerator HideVFX()
    {
        yield return new WaitForSeconds(2);
        _spawnVfx.SetActive(false);
        _spawnVfxCoroutine = null;
    }
    */

}