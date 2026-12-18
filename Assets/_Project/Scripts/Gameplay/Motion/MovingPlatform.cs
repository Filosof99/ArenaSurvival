using UnityEngine;

namespace ArenaSurvival.Gameplay.Motion
{
    /// <summary>
    /// Плавно перемещает платформу между точками маршрута Point_A и Point_B
    /// через Vector3.MoveTowards с использованием Time.deltaTime.
    /// </summary>
    public sealed class MovingPlatform : MonoBehaviour
    {
        [Header("Route")]
        [SerializeField]
        private Transform pointA;

        [SerializeField]
        private Transform pointB;

        [Header("Movement")]
        [SerializeField, Min(0f)]
        private float speed = 2f;

        [SerializeField, Min(0f)]
        private float waitTime = 0.5f;

        [SerializeField]
        private bool startAtPointA = true;

        private Transform currentTarget;
        private int direction = 1;
        private float waitTimer;

        public Vector3 FrameDelta { get; private set; }
        public Transform PointA => pointA;
        public Transform PointB => pointB;
        public float Speed => speed;
        public float WaitTime => waitTime;
        public bool IsWaiting => waitTimer > 0f;
        public Transform CurrentTarget => currentTarget;

        private void Awake()
        {
            ResetToStart();
        }

        private void Update()
        {
            Vector3 previousPosition = transform.position;
            Tick(Time.deltaTime);
            FrameDelta = transform.position - previousPosition;
        }

        private void OnDisable()
        {
            FrameDelta = Vector3.zero;
        }

        /// <summary>
        /// Сбрасывает платформу в начальную точку маршрута.
        /// </summary>
        public void ResetToStart()
        {
            if (pointA == null || pointB == null)
            {
                currentTarget = null;
                waitTimer = 0f;
                return;
            }

            transform.position = startAtPointA ? pointA.position : pointB.position;
            direction = startAtPointA ? 1 : -1;
            currentTarget = direction > 0 ? pointB : pointA;
            waitTimer = 0f;
            FrameDelta = Vector3.zero;
        }

        /// <summary>
        /// Один шаг движения с заданным интервалом времени.
        /// Update передаёт Time.deltaTime; метод также используется в проверках
        /// независимости движения от частоты кадров.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (pointA == null || pointB == null || deltaTime <= 0f)
            {
                return;
            }

            if (currentTarget == null)
            {
                ResetToStart();
            }

            if (waitTimer > 0f)
            {
                waitTimer -= deltaTime;
                if (waitTimer > 0f)
                {
                    return;
                }

                waitTimer = 0f;
            }

            Vector3 targetPosition = currentTarget.position;
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                speed * deltaTime);

            if ((transform.position - targetPosition).sqrMagnitude <= 0.000001f)
            {
                transform.position = targetPosition;
                waitTimer = waitTime;
                direction = -direction;
                currentTarget = direction > 0 ? pointB : pointA;
            }
        }
    }
}
