using System;
using ArenaSurvival.Gameplay.Core;
using UnityEngine;

namespace ArenaSurvival.Gameplay.Beacon
{
    /// <summary>
    /// Хранит состояние маяка, управляет Light
    /// и визуальными объектами.
    /// </summary>
    public sealed class StatefulBeacon : MonoBehaviour, IStateful
    {
        [Header("Visual Objects")]
        [SerializeField]
        private Light beaconLight;

        [SerializeField]
        private GameObject activeVisual;

        [SerializeField]
        private GameObject brokenVisual;

        [Header("State")]
        [SerializeField]
        private BeaconState initialState =
            BeaconState.Inactive;

        private BeaconState currentState;

        public event Action<BeaconState> StateChanged;

        public BeaconState CurrentState => currentState;

        public string CurrentStateName => currentState.ToString();

        private void Awake()
        {
            ApplyState(initialState, notify: false);
        }

        public void Activate()
        {
            if (currentState == BeaconState.Broken)
            {
                return;
            }

            ApplyState(BeaconState.Active);
        }

        public void Deactivate()
        {
            if (currentState == BeaconState.Broken)
            {
                return;
            }

            ApplyState(BeaconState.Inactive);
        }

        public void Break()
        {
            ApplyState(BeaconState.Broken);
        }

        public void Repair()
        {
            if (currentState != BeaconState.Broken)
            {
                return;
            }

            ApplyState(BeaconState.Inactive);
        }

        public void ToggleActive()
        {
            if (currentState == BeaconState.Active)
            {
                Deactivate();
                return;
            }

            if (currentState == BeaconState.Inactive)
            {
                Activate();
            }
        }

        private void ApplyState(
            BeaconState newState,
            bool notify = true)
        {
            bool stateChanged = currentState != newState;

            currentState = newState;

            RefreshVisuals();

            if (notify && stateChanged)
            {
                StateChanged?.Invoke(currentState);
            }
        }

        private void RefreshVisuals()
        {
            bool isActive = currentState == BeaconState.Active;
            bool isBroken = currentState == BeaconState.Broken;

            if (beaconLight != null)
            {
                beaconLight.enabled = isActive;
            }

            if (activeVisual != null)
            {
                activeVisual.SetActive(isActive);
            }

            if (brokenVisual != null)
            {
                brokenVisual.SetActive(isBroken);
            }
        }
    }
}
