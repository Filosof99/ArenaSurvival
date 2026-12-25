using UnityEngine;

namespace ArenaSurvival.Gameplay.Interaction
{
    public sealed class RaycastDoor : MonoBehaviour, IRaycastInteractable
    {
        [SerializeField]
        private string doorId = "InteractiveDoor";

        [SerializeField]
        private Transform doorPanel;

        [SerializeField]
        private Collider blockingCollider;

        [SerializeField]
        private float openAngleY = 90f;

        [SerializeField]
        private bool isLocked;

        [SerializeField]
        private bool isOpen;

        private Quaternion closedLocalRotation;
        private Quaternion openLocalRotation;
        private bool cached;

        public string DoorId => doorId;
        public bool IsOpen => isOpen;
        public bool IsLocked => isLocked;
        public bool CanInteract => !isLocked;
        public Transform DoorPanel => doorPanel;

        public string InteractionPrompt =>
            isLocked ? "Дверь заблокирована" : (isOpen ? "Закрыть дверь" : "Открыть дверь");

        private void Awake()
        {
            if (blockingCollider == null)
            {
                blockingCollider = GetComponent<Collider>();
            }

            CachePanel();
            ApplyColliderState();
        }

        private void CachePanel()
        {
            if (cached || doorPanel == null)
            {
                return;
            }

            closedLocalRotation = doorPanel.localRotation;
            openLocalRotation = closedLocalRotation * Quaternion.Euler(0f, openAngleY, 0f);
            cached = true;
            doorPanel.localRotation = isOpen ? openLocalRotation : closedLocalRotation;
        }

        private void ApplyColliderState()
        {
            if (blockingCollider != null)
            {
                blockingCollider.enabled = !isOpen;
            }
        }

        public void Interact()
        {
            if (isLocked)
            {
                Debug.Log($"[RaycastDoor] '{doorId}': заблокирована", this);
                return;
            }

            CachePanel();
            isOpen = !isOpen;

            if (doorPanel != null)
            {
                doorPanel.localRotation = isOpen ? openLocalRotation : closedLocalRotation;
            }

            ApplyColliderState();
            Physics.SyncTransforms();

            string state = isOpen ? "открыта" : "закрыта";
            Debug.Log($"[RaycastDoor] '{doorId}': {state}; угол={openAngleY:F0}°", this);
        }

        public void SetDoorPanel(Transform panel)
        {
            doorPanel = panel;
            cached = false;
        }

        public void SetBlockingCollider(Collider collider)
        {
            blockingCollider = collider;
            ApplyColliderState();
        }

        public void SetOpenAngleY(float angle)
        {
            openAngleY = angle;
            cached = false;
        }

        public void SetDoorId(string id)
        {
            doorId = id;
        }

        public void SetLocked(bool locked)
        {
            isLocked = locked;
        }
    }
}
