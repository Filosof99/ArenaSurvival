using UnityEngine;

namespace ArenaSurvival.Gameplay.PhysicsMechanics
{
    /// <summary>
    /// Импульсный трамплин: при входе Rigidbody в trigger один раз применяет
    /// AddForce с ForceMode.Impulse. Импульс мгновенно меняет скорость тела.
    /// </summary>
    public sealed class LaunchPad : MonoBehaviour
    {
        [Header("Impulse")]
        [SerializeField]
        private Vector3 launchDirection = new Vector3(0.15f, 1f, 0.25f);

        [SerializeField, Min(0f)]
        private float impulseStrength = 7.5f;

        public Vector3 LaunchDirection => launchDirection;
        public float ImpulseStrength => impulseStrength;

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            if (body == null || body.isKinematic)
            {
                return;
            }

            ApplyImpulse(body);
        }

        public void ApplyImpulse(Rigidbody body)
        {
            if (body == null || body.isKinematic)
            {
                return;
            }

            Vector3 direction = launchDirection.sqrMagnitude > 0.0001f
                ? launchDirection.normalized
                : Vector3.up;

            body.AddForce(direction * impulseStrength, ForceMode.Impulse);
            Debug.Log($"[LaunchPad] Impulse {impulseStrength:F1} to {body.name}, direction={direction.ToString("F2")}", this);
        }
    }
}
