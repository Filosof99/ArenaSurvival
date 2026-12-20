using UnityEngine;

namespace ArenaSurvival.Gameplay.Interaction
{
    /// <summary>
    /// Контрольная точка: при входе Player в Trigger становится активной
    /// и сохраняет позицию возврата для DamageZoneController.
    /// </summary>
    public sealed class Checkpoint : MonoBehaviour
    {
        public static Checkpoint Active { get; private set; }

        [SerializeField]
        private Vector3 respawnOffset = new Vector3(0f, 0.1f, 0f);

        [SerializeField]
        private Color inactiveColor = new Color(0.2f, 0.45f, 0.85f, 1f);

        [SerializeField]
        private Color activeColor = new Color(0.2f, 0.9f, 0.35f, 1f);

        private Renderer indicatorRenderer;

        public Vector3 RespawnPosition =>
            transform.position + transform.TransformVector(respawnOffset);

        public bool IsActive => Active == this;

        private void Awake()
        {
            indicatorRenderer = GetComponentInChildren<Renderer>();
            SetColor(inactiveColor);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            Activate();
        }

        public void Activate()
        {
            if (Active != null && Active != this)
            {
                Active.SetColor(inactiveColor);
            }

            Active = this;
            SetColor(activeColor);

            Debug.Log(
                $"[Checkpoint] Активирован: {name}; точка возврата {RespawnPosition.ToString("F2")}",
                this);
        }

        private void SetColor(Color color)
        {
            if (indicatorRenderer != null)
            {
                indicatorRenderer.material.color = color;
            }
        }

        private void OnDisable()
        {
            if (Active == this)
            {
                Active = null;
            }
        }
    }
}
