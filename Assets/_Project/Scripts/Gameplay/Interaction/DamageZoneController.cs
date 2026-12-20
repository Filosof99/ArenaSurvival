using UnityEngine;

namespace ArenaSurvival.Gameplay.Interaction
{
    /// <summary>
    /// Опасная Trigger-зона: при входе Player наносит урон и возвращает
    /// персонажа на активный Checkpoint.
    /// </summary>
    public sealed class DamageZoneController : MonoBehaviour
    {
        [SerializeField, Min(0)]
        private int damage = 1;

        public int Damage => damage;
        public int DamageCount { get; private set; }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            ApplyDamage(other);
        }

        public void ApplyDamage(Collider playerCollider)
        {
            DamageCount++;

            Checkpoint checkpoint = Checkpoint.Active;
            if (checkpoint == null)
            {
                Debug.LogWarning(
                    $"[DamageZone] Player вошёл в {name}, но активный Checkpoint не найден",
                    this);
                return;
            }

            CharacterController controller = playerCollider.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            playerCollider.transform.SetPositionAndRotation(
                checkpoint.RespawnPosition,
                playerCollider.transform.rotation);

            if (controller != null)
            {
                controller.enabled = true;
            }

            Debug.Log(
                $"[DamageZone] Player получил урон {damage} и возвращён на Checkpoint '{checkpoint.name}' ({checkpoint.RespawnPosition.ToString("F2")})",
                this);
        }
    }
}
