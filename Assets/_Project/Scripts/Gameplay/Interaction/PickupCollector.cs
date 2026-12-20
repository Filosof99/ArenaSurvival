using UnityEngine;

namespace ArenaSurvival.Gameplay.Interaction
{
    /// <summary>
    /// Сборщик ресурсов на Player: хранит счётчик и подтверждает сбор в Console.
    /// </summary>
    public sealed class PickupCollector : MonoBehaviour
    {
        [SerializeField]
        private int resourceCount;

        public int ResourceCount => resourceCount;
        public string LastPickupId { get; private set; }

        public void Collect(Pickup pickup)
        {
            if (pickup == null)
            {
                return;
            }

            resourceCount += pickup.Value;
            LastPickupId = pickup.PickupId;

            Debug.Log(
                $"[PickupCollector] Получен ресурс '{pickup.PickupId}' (+{pickup.Value}). Всего ресурсов: {resourceCount}",
                this);
        }
    }
}
