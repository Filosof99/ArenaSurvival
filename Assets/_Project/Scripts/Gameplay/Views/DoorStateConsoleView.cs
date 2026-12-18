using ArenaSurvival.Gameplay.Door;
using UnityEngine;

namespace ArenaSurvival.Gameplay.Views
{
    /// <summary>
    /// Подписывается на StateChanged двери
    /// и выводит изменения в Console.
    /// </summary>
    public sealed class DoorStateConsoleView : MonoBehaviour
    {
        [SerializeField]
        private StatefulDoor door;

        private void OnEnable()
        {
            if (door == null)
            {
                Debug.LogError(
                    "DoorStateConsoleView: Door не назначена.",
                    this);

                return;
            }

            door.StateChanged += HandleDoorStateChanged;

            Debug.Log(
                $"DoorStateConsoleView: подписка создана. " +
                $"Текущее состояние: {door.CurrentStateName}",
                this);
        }

        private void OnDisable()
        {
            if (door != null)
            {
                door.StateChanged -= HandleDoorStateChanged;
            }
        }

        private void HandleDoorStateChanged(DoorState state)
        {
            Debug.Log(
                $"DoorStateConsoleView: дверь изменила " +
                $"состояние на {state}.",
                this);
        }
    }
}
