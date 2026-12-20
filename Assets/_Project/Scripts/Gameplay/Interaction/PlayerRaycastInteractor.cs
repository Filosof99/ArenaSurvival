using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaSurvival.Gameplay.Interaction
{
    public sealed class PlayerRaycastInteractor : MonoBehaviour
    {
        [SerializeField]
        private Camera interactionCamera;

        [SerializeField]
        private LayerMask interactionMask;

        [SerializeField, Min(0.1f)]
        private float interactionDistance = 6f;

        public Camera InteractionCamera => interactionCamera;
        public LayerMask InteractionMask => interactionMask;
        public float InteractionDistance => interactionDistance;
        public IRaycastInteractable CurrentTarget { get; private set; }
        public RaycastHit CurrentHit { get; private set; }
        public bool HasTarget => CurrentTarget != null;

        private void Awake()
        {
            if (interactionCamera == null)
            {
                interactionCamera = GetComponentInChildren<Camera>();
            }
        }

        private void Update()
        {
            UpdateTarget();

            if (CurrentTarget == null || !CurrentTarget.CanInteract)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                TryInteract();
            }
        }

        public bool TryInteract()
        {
            UpdateTarget();

            if (CurrentTarget == null || !CurrentTarget.CanInteract)
            {
                return false;
            }

            IRaycastInteractable target = CurrentTarget;
            Debug.Log(
                $"[PlayerRaycastInteractor] Взаимодействие: {CurrentHit.collider.name} ({target.InteractionPrompt})",
                this);
            target.Interact();
            return true;
        }

        public void UpdateTarget()
        {
            IRaycastInteractable previous = CurrentTarget;
            CurrentTarget = null;

            if (interactionCamera == null)
            {
                interactionCamera = GetComponentInChildren<Camera>();
            }

            if (interactionCamera == null)
            {
                return;
            }

            Ray ray = new Ray(
                interactionCamera.transform.position,
                interactionCamera.transform.forward);

            if (!Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    interactionDistance,
                    interactionMask,
                    QueryTriggerInteraction.Ignore))
            {
                return;
            }

            CurrentHit = hit;
            MonoBehaviour[] behaviours = hit.collider.GetComponentsInParent<MonoBehaviour>(true);
            IRaycastInteractable found = null;

            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IRaycastInteractable candidate)
                {
                    found = candidate;
                    break;
                }
            }

            CurrentTarget = found;

            if (found != null && !ReferenceEquals(previous, found))
            {
                Debug.Log(
                    $"[PlayerRaycastInteractor] Raycast выбрал: {hit.collider.name} — {found.InteractionPrompt}",
                    this);
            }
        }

        public void SetCamera(Camera camera)
        {
            interactionCamera = camera;
        }

        public void SetInteractionMask(LayerMask mask)
        {
            interactionMask = mask;
        }

        public void SetInteractionDistance(float distance)
        {
            interactionDistance = Mathf.Max(0.1f, distance);
        }
    }
}
