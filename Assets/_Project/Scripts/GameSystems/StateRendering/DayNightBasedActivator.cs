using System.Collections;
using UnityEngine;

namespace BitCraft
{
    public class DayNightBasedActivator : MonoBehaviour
    {
        [SerializeField]
        private ActiveTimeOfDay _activeTimeOfDay = ActiveTimeOfDay.Night;

        private static readonly WaitForSeconds WaitForSeconds = new(60);

        private void Awake()
        {
            if (SharedGameObject.Instance != null)
            {
                SharedGameObject.Instance.StartCoroutine(UpdateActiveState());
            }
        }

        private void OnDestroy()
        {
            if (SharedGameObject.Instance != null)
            {
                SharedGameObject.Instance.StopCoroutine(UpdateActiveState());
            }
        }

        private IEnumerator UpdateActiveState()
        {
            while (this != null)
            {
                if (DayNightCycle.IsDay)
                {
                    SetActive(_activeTimeOfDay == ActiveTimeOfDay.Day);
                }
                else
                {
                    SetActive(_activeTimeOfDay == ActiveTimeOfDay.Night);
                }

                yield return WaitForSeconds;
            }
        }

        private void SetActive(bool active)
        {
            if (gameObject.activeInHierarchy != active)
            {
                gameObject.SetActive(active);
            }
        }

        private enum ActiveTimeOfDay
        {
            Day,
            Night
        }
    }
}