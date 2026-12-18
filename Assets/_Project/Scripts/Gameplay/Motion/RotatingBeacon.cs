using UnityEngine;

namespace ArenaSurvival.Gameplay.Motion
{
    /// <summary>
    /// Вращает подвижную часть маяка через Transform.Rotate.
    /// Скорость и ось вращения задаются в Inspector.
    /// </summary>
    public sealed class RotatingBeacon : MonoBehaviour
    {
        [Header("Rotation")]
        [SerializeField]
        private Transform rotatingPart;

        [SerializeField]
        private Vector3 rotationAxis = Vector3.up;

        [SerializeField]
        private float rotationSpeed = 90f;

        public Transform RotatingPart => rotatingPart;
        public Vector3 RotationAxis => rotationAxis;
        public float RotationSpeed => rotationSpeed;

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Выполняет поворот на угол rotationSpeed * deltaTime вокруг rotationAxis.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (rotatingPart == null || deltaTime <= 0f)
            {
                return;
            }

            Vector3 axis = rotationAxis.sqrMagnitude > 0.0001f
                ? rotationAxis.normalized
                : Vector3.up;

            rotatingPart.Rotate(axis, rotationSpeed * deltaTime, Space.Self);
        }
    }
}
