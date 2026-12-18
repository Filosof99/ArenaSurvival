using ArenaSurvival.Gameplay.Beacon;
using UnityEngine;

namespace ArenaSurvival.Gameplay.Views
{
    /// <summary>
    /// Подписывается на StateChanged маяка
    /// и выводит изменения в Console.
    /// </summary>
    public sealed class BeaconStateConsoleView : MonoBehaviour
    {
        [SerializeField]
        private StatefulBeacon beacon;

        private void OnEnable()
        {
            if (beacon == null)
            {
                Debug.LogError(
                    "BeaconStateConsoleView: Beacon не назначен.",
                    this);

                return;
            }

            beacon.StateChanged += HandleBeaconStateChanged;

            Debug.Log(
                $"BeaconStateConsoleView: подписка создана. " +
                $"Текущее состояние: {beacon.CurrentStateName}",
                this);
        }

        private void OnDisable()
        {
            if (beacon != null)
            {
                beacon.StateChanged -= HandleBeaconStateChanged;
            }
        }

        private void HandleBeaconStateChanged(BeaconState state)
        {
            Debug.Log(
                $"BeaconStateConsoleView: маяк изменил " +
                $"состояние на {state}.",
                this);
        }
    }
}
