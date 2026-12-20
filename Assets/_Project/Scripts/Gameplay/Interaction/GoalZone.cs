using UnityEngine;

namespace ArenaSurvival.Gameplay.Interaction
{
    /// <summary>
    /// Целевая Trigger-зона: подтверждает достижение цели при входе Player.
    /// </summary>
    public sealed class GoalZone : MonoBehaviour
    {
        [SerializeField]
        private string goalName = "GoalZone";

        public bool IsReached { get; private set; }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (!IsReached)
            {
                IsReached = true;
                Debug.Log($"[GoalZone] Цель '{goalName}' достигнута", this);
            }
            else
            {
                Debug.Log($"[GoalZone] Player повторно вошёл в зону '{goalName}'", this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                Debug.Log($"[GoalZone] Player покинул зону '{goalName}'", this);
            }
        }
    }
}
