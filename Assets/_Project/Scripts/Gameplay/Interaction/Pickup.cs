using UnityEngine;

namespace ArenaSurvival.Gameplay.Interaction
{
    /// <summary>
    /// Подбираемый предмет: при входе Player в Trigger передаёт ресурс
    /// PickupCollector и деактивирует предмет.
    /// </summary>
    public sealed class Pickup : MonoBehaviour
    {
        [SerializeField]
        private string pickupId = "Resource";

        [SerializeField, Min(1)]
        private int value = 1;

        private bool collected;

        public string PickupId => pickupId;
        public int Value => value;

        private void OnTriggerEnter(Collider other)
        {
            if (collected)
            {
                return;
            }

            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (!other.TryGetComponent(out PickupCollector collector))
            {
                return;
            }

            collected = true;
            collector.Collect(this);
            Debug.Log($"[Pickup] Предмет '{pickupId}' собран и деактивирован: {name}", this);
            gameObject.SetActive(false);
        }
    }
}
