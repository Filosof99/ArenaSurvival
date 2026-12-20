using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival.Gameplay.PhysicsMechanics
{
    /// <summary>
    /// Непрерывная зона силы: в FixedUpdate применяет AddForce с ForceMode.Force
    /// к каждому Rigidbody внутри trigger. Сила действует каждый физический кадр,
    /// поэтому скорость растёт постепенно, в отличие от импульса трамплина.
    /// </summary>
    public sealed class ForceZone : MonoBehaviour
    {
        [Header("Continuous Force")]
        [SerializeField]
        private Vector3 forceDirection = Vector3.right;

        [SerializeField, Min(0f)]
        private float forceStrength = 24f;

        private readonly HashSet<Rigidbody> bodiesInside = new();

        public Vector3 ForceDirection => forceDirection;
        public float ForceStrength => forceStrength;
        public int BodiesInsideCount => bodiesInside.Count;

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            if (body != null && !body.isKinematic)
            {
                bodiesInside.Add(body);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            if (body != null)
            {
                bodiesInside.Remove(body);
            }
        }

        private void FixedUpdate()
        {
            Vector3 direction = forceDirection.sqrMagnitude > 0.0001f
                ? forceDirection.normalized
                : Vector3.right;

            foreach (Rigidbody body in bodiesInside)
            {
                if (body == null || body.isKinematic)
                {
                    continue;
                }

                body.AddForce(direction * forceStrength, ForceMode.Force);
            }
        }

        private void OnDisable()
        {
            bodiesInside.Clear();
        }
    }
}
