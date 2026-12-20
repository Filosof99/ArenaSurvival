using ArenaSurvival.Gameplay.Beacon;
using ArenaSurvival.Gameplay.Door;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaSurvival.Gameplay.Debugging
{
    /// <summary>
    /// Временный учебный контроллер.
    ///
    /// В следующих лабораторных работах будет заменён
    /// Trigger-зонами и Raycast-взаимодействием.
    /// </summary>
    public sealed class StateDemoController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private StatefulDoor targetDoor;

        [SerializeField]
        private StatefulBeacon targetBeacon;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return;
            }

            // Door:
            // 1 — снять блокировку.
            // 2 — открыть или закрыть.
            // 3 — запереть.
            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                targetDoor?.Unlock();
            }

            if (keyboard.digit2Key.wasPressedThisFrame)
            {
                targetDoor?.ToggleOpenClosed();
            }

            if (keyboard.digit3Key.wasPressedThisFrame)
            {
                targetDoor?.Lock();
            }

            // Beacon:
            // 4 — включить или выключить.
            // 5 — сломать.
            // 6 — отремонтировать.
            if (keyboard.digit4Key.wasPressedThisFrame)
            {
                targetBeacon?.ToggleActive();
            }

            if (keyboard.digit5Key.wasPressedThisFrame)
            {
                targetBeacon?.Break();
            }

            if (keyboard.digit6Key.wasPressedThisFrame)
            {
                targetBeacon?.Repair();
            }
        }
    }
}
