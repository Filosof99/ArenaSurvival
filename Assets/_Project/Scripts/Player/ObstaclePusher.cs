using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival.Player
{
    /// <summary>
    /// Передаёт ограниченный импульс Rigidbody-объектам,
    /// с которыми сталкивается CharacterController.
    ///
    /// Логика вынесена из PlayerMovement, потому что
    /// толкание препятствий является отдельной ответственностью.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class ObstaclePusher : MonoBehaviour
    {
        [Header("Push Settings")]
        [SerializeField, Min(0f)]
        private float pushImpulsePerSpeedUnit = 1.0f;

        [SerializeField, Min(0f)]
        private float maximumImpulse = 8f;

        [SerializeField, Min(0f)]
        private float maximumPushableMass = 10f;

        [SerializeField, Min(0f)]
        private float minimumPlayerSpeed = 0.5f;

        [SerializeField, Min(0f)]
        private float repeatPushDelay = 0.08f;

        private PlayerMovement playerMovement;

        // Храним время последнего импульса для каждого Rigidbody.
        // Это защищает объект от множества импульсов подряд,
        // пока Player остаётся с ним в контакте.
        private readonly Dictionary<int, float>
            lastPushTimeByBody = new();

        private void Awake()
        {
            playerMovement =
                GetComponent<PlayerMovement>();
        }

        private void OnControllerColliderHit(
            ControllerColliderHit hit)
        {
            Rigidbody hitBody =
                hit.collider.attachedRigidbody;

            // Статические Collider не имеют Rigidbody.
            // Kinematic Rigidbody не должен реагировать на силу.
            if (hitBody == null || hitBody.isKinematic)
            {
                return;
            }

            if (hitBody.mass > maximumPushableMass)
            {
                return;
            }

            float playerSpeed =
                playerMovement.CurrentHorizontalSpeed;

            if (playerSpeed < minimumPlayerSpeed)
            {
                return;
            }

            // Убираем вертикальную составляющую,
            // чтобы Player не подбрасывал объект вверх.
            Vector3 pushDirection =
                Vector3.ProjectOnPlane(
                    hit.moveDirection,
                    Vector3.up);

            if (pushDirection.sqrMagnitude < 0.001f)
            {
                return;
            }

            Vector3 pushDir = pushDirection.normalized;

            if (Vector3.Dot(hitBody.linearVelocity, pushDir) >= playerSpeed)
            {
                return;
            }

            if (IsBlockedByStaticGeometry(hitBody, hit.collider, pushDir))
            {
                return;
            }

            int bodyId =
                hitBody.GetInstanceID();

            if (lastPushTimeByBody.TryGetValue(
                    bodyId,
                    out float lastPushTime) &&
                Time.time - lastPushTime <
                repeatPushDelay)
            {
                return;
            }

            float impulse = Mathf.Min(
                playerSpeed * pushImpulsePerSpeedUnit,
                maximumImpulse);

            hitBody.AddForceAtPosition(
                pushDir * impulse,
                hit.point,
                ForceMode.Impulse);

            lastPushTimeByBody[bodyId] =
                Time.time;
        }

        private static bool IsBlockedByStaticGeometry(
            Rigidbody body,
            Collider bodyCollider,
            Vector3 pushDirection)
        {
            if (body == null || bodyCollider == null)
            {
                return false;
            }

            Bounds bounds = bodyCollider.bounds;
            float extent = Mathf.Abs(Vector3.Dot(pushDirection, bounds.extents));
            float checkDistance = extent + 0.08f;

            RaycastHit[] hits = Physics.RaycastAll(
                bounds.center,
                pushDirection,
                checkDistance,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider other = hits[i].collider;
                if (other == null ||
                    other == bodyCollider ||
                    other.transform.IsChildOf(body.transform))
                {
                    continue;
                }

                Rigidbody otherBody = other.attachedRigidbody;
                if (otherBody == null || otherBody.isKinematic)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
