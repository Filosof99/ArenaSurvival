using System;
using ArenaSurvival.Gameplay.Core;
using UnityEngine;

namespace ArenaSurvival.Gameplay.Door
{
    /// <summary>
    /// Хранит логическое состояние двери,
    /// обновляет визуальные объекты и публикует событие.
    ///
    /// Плавная анимация будет добавлена позднее
    /// через Animator Controller.
    /// </summary>
    public sealed class StatefulDoor : MonoBehaviour, IStateful
    {
        [Header("Visual Objects")]
        [SerializeField]
        private GameObject closedVisual;

        [SerializeField]
        private GameObject openVisual;

        [SerializeField]
        private GameObject lockedIndicator;

        [Header("State")]
        [SerializeField]
        private DoorState initialState = DoorState.Locked;

        private DoorState currentState;

        /// <summary>
        /// Срабатывает после успешного изменения состояния.
        /// Подписчики не управляют дверью напрямую,
        /// а только реагируют на уже произошедшее изменение.
        /// </summary>
        public event Action<DoorState> StateChanged;

        public DoorState CurrentState => currentState;

        public string CurrentStateName => currentState.ToString();

        private void Awake()
        {
            // Начальная инициализация не должна вызывать
            // событие до подключения подписчиков.
            ApplyState(initialState, notify: false);
        }

        public void Lock()
        {
            if (currentState == DoorState.Open)
            {
                return;
            }

            ApplyState(DoorState.Locked);
        }

        public void Unlock()
        {
            if (currentState != DoorState.Locked)
            {
                return;
            }

            ApplyState(DoorState.Closed);
        }

        public void Open()
        {
            if (currentState != DoorState.Closed)
            {
                return;
            }

            ApplyState(DoorState.Open);
        }

        public void Close()
        {
            if (currentState != DoorState.Open)
            {
                return;
            }

            ApplyState(DoorState.Closed);
        }

        public void ToggleOpenClosed()
        {
            if (currentState == DoorState.Open)
            {
                Close();
                return;
            }

            if (currentState == DoorState.Closed)
            {
                Open();
            }
        }

        private void ApplyState(
            DoorState newState,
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
            if (closedVisual != null)
            {
                closedVisual.SetActive(
                    currentState != DoorState.Open);
            }

            if (openVisual != null)
            {
                openVisual.SetActive(
                    currentState == DoorState.Open);
            }

            if (lockedIndicator != null)
            {
                lockedIndicator.SetActive(
                    currentState == DoorState.Locked);
            }
        }
    }
}
