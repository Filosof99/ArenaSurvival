using UnityEngine;

namespace ArenaSurvival.Gameplay.Motion
{
    /// <summary>
    /// Переносит Player вместе с кинематической платформой:
    /// при контакте с верхней поверхностью MovingPlatform в LateUpdate
    /// добавляет смещение платформы за текущий кадр через CharacterController.Move.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlatformRider : MonoBehaviour
    {
        private CharacterController characterController;
        private MovingPlatform activePlatform;
        private int lastContactFrame = -10;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.5f)
            {
                return;
            }

            MovingPlatform platform = hit.collider.GetComponentInParent<MovingPlatform>();
            if (platform == null)
            {
                return;
            }

            activePlatform = platform;
            lastContactFrame = Time.frameCount;
        }

        private void LateUpdate()
        {
            if (activePlatform == null)
            {
                return;
            }

            if (Time.frameCount - lastContactFrame > 2)
            {
                activePlatform = null;
                return;
            }

            Vector3 delta = activePlatform.FrameDelta;
            if (delta.sqrMagnitude > 0.0000001f)
            {
                characterController.Move(delta);
            }
        }
    }
}
