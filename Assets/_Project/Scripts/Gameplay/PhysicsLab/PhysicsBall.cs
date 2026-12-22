using UnityEngine;

namespace ArenaSurvival.Gameplay.PhysicsLab
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class PhysicsBall : MonoBehaviour
    {
        [SerializeField, Min(0f)]
        private float impulseStrength = 4f;

        public float ImpulseStrength => impulseStrength;

        [ContextMenu("Apply Test Impulse (Play)")]
        public void ApplyTestImpulse()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
            {
                body.AddForce(Vector3.right * impulseStrength, ForceMode.Impulse);
            }
        }
    }
}
