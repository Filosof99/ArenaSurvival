using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Gameplay.Interaction
{
    public sealed class ReturnToMenuInteractable : MonoBehaviour, IRaycastInteractable
    {
        public const string MainMenuSceneName = "MainMenu";

        [SerializeField]
        private string prompt = "Вернуться в главное меню";

        public string InteractionPrompt => prompt;
        public bool CanInteract => true;

        public void Interact()
        {
            Debug.Log("[ReturnToMenu] Возврат в MainMenu через SceneManager.LoadScene", this);
            SceneManager.LoadScene(MainMenuSceneName);
        }
    }
}
