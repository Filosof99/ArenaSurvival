using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Gameplay.Menu
{
    public sealed class MainMenuController : MonoBehaviour
    {
        public const string ArenaSceneName = "Arena_01";
        public const string MainMenuSceneName = "MainMenu";

        private void Awake()
        {
            if (EventSystem.current == null)
            {
                return;
            }

            var inputModule = EventSystem.current.GetComponent<InputSystemUIInputModule>();
            if (inputModule != null && inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }
        }

        public void StartGame()
        {
            Debug.Log("[MainMenu] Start -> SceneManager.LoadScene('Arena_01')", this);
            SceneManager.LoadScene(ArenaSceneName);
        }
    }
}
