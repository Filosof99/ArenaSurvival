using UnityEngine;

namespace ArenaSurvival.Gameplay.Interaction
{
    /// <summary>
    /// Активационный Trigger: включает или выключает целевой объект
    /// при входе и выходе Player.
    /// </summary>
    public sealed class ActivationTrigger : MonoBehaviour
    {
        [SerializeField]
        private GameObject target;

        [SerializeField]
        private bool activateOnEnter = true;

        public bool IsActivated { get; private set; }
        public GameObject Target => target;
        public bool ActivateOnEnter => activateOnEnter;

        public void SetTarget(GameObject targetObject)
        {
            target = targetObject;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player") || target == null || IsActivated)
            {
                return;
            }

            IsActivated = true;
            target.SetActive(activateOnEnter);

            Debug.Log(
                $"[ActivationTrigger] {name}: OnTriggerEnter Player -> {target.name}.SetActive({activateOnEnter})",
                this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player") || target == null || !IsActivated)
            {
                return;
            }

            IsActivated = false;
            target.SetActive(!activateOnEnter);

            Debug.Log(
                $"[ActivationTrigger] {name}: OnTriggerExit Player -> {target.name}.SetActive({!activateOnEnter})",
                this);
        }
    }
}
